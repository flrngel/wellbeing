namespace Wellbeing.Core;

public sealed class Preferences
{
    private int durationSeconds = 6;
    private int rotationMinutes = 10;

    public bool ExitLocked { get; set; }
    public bool PauseInFullscreen { get; set; } = true;
    public bool ReducedMotion { get; set; }
    public bool ShowCaptions { get; set; } = true;
    public bool OnlyWhenActive { get; set; } = true;
    public bool AllDisplays { get; set; }
    public bool RotateReminders { get; set; } = true;
    public int RotationMinutes
    {
        get => rotationMinutes;
        set => rotationMinutes = Math.Clamp(value, 1, 240);
    }

    public int DurationSeconds
    {
        get => durationSeconds;
        set => durationSeconds = Math.Clamp(value, 3, 15);
    }

    public Dictionary<ReminderKind, ReminderRule> Reminders { get; set; } =
        Enum.GetValues<ReminderKind>().ToDictionary(kind => kind, DefaultRule);

    internal ReminderRule RuleFor(ReminderKind kind) => Reminders.GetValueOrDefault(kind) ?? DefaultRule(kind);

    private static ReminderRule DefaultRule(ReminderKind kind)
    {
        var cue = Cue.Get(kind);
        return new ReminderRule { Minutes = cue.Minutes, Enabled = cue.InStarterSet };
    }

    // A pre-rotation file must not silently opt its owner into extra reminders.
    internal static Preferences LegacyDefaults()
    {
        var original = new Preferences { RotateReminders = false };
        foreach (var (kind, rule) in original.Reminders)
            rule.Enabled = kind is ReminderKind.Blink or ReminderKind.Distance or ReminderKind.Posture
                or ReminderKind.Feet or ReminderKind.Shoulders or ReminderKind.Stand;
        return original;
    }
}

public sealed class ReminderRule
{
    private int minutes = 1;

    public bool Enabled { get; set; }

    public int Minutes
    {
        get => minutes;
        set => minutes = Math.Clamp(value, 1, 240);
    }
}
