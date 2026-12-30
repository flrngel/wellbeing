using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Wellbeing.Core;

public sealed class PreferenceStore(string path)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter<ReminderKind>(JsonNamingPolicy.CamelCase) }
    };

    private readonly string path = Path.GetFullPath(path);
    private readonly object sync = new();

    /// <summary>Loads saved settings, or defaults if the file is missing or malformed.</summary>
    /// <remarks>Malformed content is backed up before defaults are returned. File access and backup errors propagate.</remarks>
    public Preferences Load()
    {
        lock (sync)
        {
            byte[] json;
            try
            {
                json = File.ReadAllBytes(path);
            }
            catch (FileNotFoundException)
            {
                return new Preferences();
            }
            catch (DirectoryNotFoundException)
            {
                return new Preferences();
            }

            try
            {
                var content = json.AsSpan();
                if (content.StartsWith(Encoding.UTF8.Preamble))
                    content = content[Encoding.UTF8.Preamble.Length..];

                var stored = JsonSerializer.Deserialize<StoredPreferences>(content, JsonOptions)
                    ?? throw new JsonException("The settings file must contain an object.");

                return stored.ToPreferences();
            }
            catch (JsonException)
            {
                // Keep one copy of each distinct bad file, even across repeated sign-ins.
                var backupPath = $"{path}.{Convert.ToHexString(SHA256.HashData(json))}.corrupt";
                if (!File.Exists(backupPath) || !File.ReadAllBytes(backupPath).AsSpan().SequenceEqual(json))
                {
                    var alternate = File.Exists(backupPath) ? $"{path}.{Guid.NewGuid():N}.corrupt" : backupPath;
                    using var backup = new FileStream(alternate, FileMode.CreateNew, FileAccess.Write);
                    backup.Write(json);
                }
                return new Preferences();
            }
        }
    }

    /// <summary>Writes a complete settings file and replaces the previous file with a same-directory rename.</summary>
    /// <remarks>File access and serialization errors propagate. A failed write leaves the previous file in place.</remarks>
    public void Save(Preferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);

        lock (sync)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
            try
            {
                using (var file = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write))
                {
                    JsonSerializer.Serialize(file, preferences, JsonOptions);
                    file.Flush(flushToDisk: true);
                }

                File.Move(temporaryPath, path, overwrite: true);
            }
            finally
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private sealed class StoredPreferences
    {
        public bool? ExitLocked { get; set; }
        public bool? PauseInFullscreen { get; set; }
        public bool? ReducedMotion { get; set; }
        public bool? ShowCaptions { get; set; }
        public bool? OnlyWhenActive { get; set; }
        public bool? AllDisplays { get; set; }
        public bool? RotateReminders { get; set; }
        public int? RotationMinutes { get; set; }
        public int? DurationSeconds { get; set; }
        public Dictionary<string, JsonElement>? Reminders { get; set; }

        public Preferences ToPreferences()
        {
            var preferences = RotateReminders is null ? Preferences.LegacyDefaults() : new Preferences();
            preferences.RotateReminders = RotateReminders ?? preferences.RotateReminders;
            preferences.RotationMinutes = RotationMinutes ?? preferences.RotationMinutes;
            preferences.ExitLocked = ExitLocked ?? preferences.ExitLocked;
            preferences.PauseInFullscreen = PauseInFullscreen ?? preferences.PauseInFullscreen;
            preferences.ReducedMotion = ReducedMotion ?? preferences.ReducedMotion;
            preferences.ShowCaptions = ShowCaptions ?? preferences.ShowCaptions;
            preferences.OnlyWhenActive = OnlyWhenActive ?? preferences.OnlyWhenActive;
            preferences.AllDisplays = AllDisplays ?? preferences.AllDisplays;
            preferences.DurationSeconds = DurationSeconds ?? preferences.DurationSeconds;

            if (Reminders is null)
                return preferences;

            foreach (var (name, value) in Reminders)
            {
                if (!Enum.TryParse<ReminderKind>(name, ignoreCase: true, out var kind)
                    || !preferences.Reminders.TryGetValue(kind, out var rule))
                    continue;

                var stored = value.Deserialize<StoredRule>(JsonOptions);
                rule.Enabled = stored?.Enabled ?? rule.Enabled;
                rule.Minutes = stored?.Minutes ?? rule.Minutes;
            }

            return preferences;
        }
    }

    private sealed class StoredRule
    {
        public bool? Enabled { get; set; }
        public int? Minutes { get; set; }
    }
}
