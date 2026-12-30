using System.Text;
using Wellbeing.Core;

var start = new DateTimeOffset(2026, 1, 10, 9, 0, 0, TimeSpan.Zero);
var tests = new (string Name, Action Run)[]
{
    (nameof(DefaultsAndRanges), DefaultsAndRanges),
    (nameof(BoundariesAndDisabledReminders), BoundariesAndDisabledReminders),
    (nameof(SpacingAndFairness), SpacingAndFairness),
    (nameof(SpacingUsesDeliveryTime), SpacingUsesDeliveryTime),
    (nameof(SuspensionStartsFresh), SuspensionStartsFresh),
    (nameof(PreviewDefersOnlyDelivery), PreviewDefersOnlyDelivery),
    (nameof(LongGapsDiscardStaleReminders), LongGapsDiscardStaleReminders),
    (nameof(BackwardsClockStartsFresh), BackwardsClockStartsFresh),
    (nameof(ReconfigureDetectsInPlaceChanges), ReconfigureDetectsInPlaceChanges),
    (nameof(ResetRestartsIntervals), ResetRestartsIntervals),
    (nameof(PreferencesRoundTrip), PreferencesRoundTrip),
    (nameof(PartialPreferencesKeepDefaults), PartialPreferencesKeepDefaults),
    (nameof(CorruptionIsBackedUp), CorruptionIsBackedUp),
    (nameof(FailedReplacementKeepsPreviousFile), FailedReplacementKeepsPreviousFile)
};

var failed = 0;
foreach (var (name, run) in tests)
{
    try
    {
        run();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception error)
    {
        failed++;
        Console.Error.WriteLine($"FAIL {name}: {error}");
    }
}

Console.WriteLine($"{tests.Length - failed}/{tests.Length} tests passed");
return failed == 0 ? 0 : 1;

static void DefaultsAndRanges()
{
    var preferences = new Preferences();
    Equal(false, preferences.ExitLocked);
    Equal(true, preferences.PauseInFullscreen);
    Equal(false, preferences.ReducedMotion);
    Equal(true, preferences.ShowCaptions);
    Equal(true, preferences.OnlyWhenActive);
    Equal(false, preferences.AllDisplays);
    Equal(6, preferences.DurationSeconds);
    Equal(Enum.GetValues<ReminderKind>().Length, preferences.Reminders.Count);
    Equal("Blink,Distance,Posture,Feet,Shoulders,Stand", string.Join(',',
        preferences.Reminders.Where(rule => rule.Value.Enabled).Select(rule => rule.Key)));
    Equal(preferences.Reminders.Count, preferences.Reminders.Values.Select(rule => rule.Minutes).Distinct().Count());

    preferences.DurationSeconds = -1;
    Equal(3, preferences.DurationSeconds);
    preferences.DurationSeconds = 20;
    Equal(15, preferences.DurationSeconds);

    var blink = preferences.Reminders[ReminderKind.Blink];
    blink.Minutes = -5;
    Equal(1, blink.Minutes);
    blink.Minutes = 400;
    Equal(240, blink.Minutes);
    Equal(10, new Preferences().Reminders[ReminderKind.Blink].Minutes);
}

void BoundariesAndDisabledReminders()
{
    var preferences = EnabledOnly(ReminderKind.Blink);
    var scheduler = new Scheduler(preferences, start);
    Equal(start.AddMinutes(1), scheduler.NextDue);
    Equal(null, scheduler.Tick(start.AddMinutes(1).AddTicks(-1), false));
    Equal(ReminderKind.Blink, scheduler.Tick(start.AddMinutes(1), false));
    Equal(start.AddMinutes(2), scheduler.NextDue);

    preferences.Reminders[ReminderKind.Blink].Enabled = false;
    scheduler.Reconfigure(preferences, start.AddMinutes(1));
    Equal(null, scheduler.NextDue);
    Equal(null, scheduler.Tick(start.AddMinutes(2), false));
}

void SpacingAndFairness()
{
    var kinds = Enum.GetValues<ReminderKind>();
    var scheduler = new Scheduler(EnabledOnly(kinds), start);
    for (var minute = 1; minute <= kinds.Length * 12; minute++)
    {
        var now = start.AddMinutes(minute);
        Equal(now, scheduler.NextDue);
        Equal(kinds[(minute - 1) % kinds.Length], scheduler.Tick(now, false));
        Equal(null, scheduler.Tick(now, false));
        Equal(null, scheduler.Tick(now.AddSeconds(59), false));
    }
}

void SpacingUsesDeliveryTime()
{
    var scheduler = new Scheduler(EnabledOnly(ReminderKind.Blink, ReminderKind.Distance), start);
    var first = start.AddSeconds(90);
    Equal(ReminderKind.Blink, scheduler.Tick(first, false));
    Equal(first.AddMinutes(1), scheduler.NextDue);
    Equal(null, scheduler.Tick(start.AddMinutes(2), false));
    Equal(ReminderKind.Distance, scheduler.Tick(first.AddMinutes(1), false));
}

void SuspensionStartsFresh()
{
    var scheduler = new Scheduler(EnabledOnly(ReminderKind.Blink), start);
    Equal(null, scheduler.Tick(start.AddSeconds(50), true));
    Equal(null, scheduler.NextDue);
    Equal(null, scheduler.Tick(start.AddMinutes(1), true));

    var resume = start.AddSeconds(80);
    Equal(null, scheduler.Tick(resume, false));
    Equal(resume.AddMinutes(1), scheduler.NextDue);
    Equal(null, scheduler.Tick(resume.AddSeconds(59), false));
    Equal(ReminderKind.Blink, scheduler.Tick(resume.AddMinutes(1), false));
}

void PreviewDefersOnlyDelivery()
{
    var scheduler = new Scheduler(EnabledOnly(ReminderKind.Blink), start);
    Equal(null, scheduler.Tick(start, true));
    Equal(null, scheduler.Tick(start.AddSeconds(10), false, displayAvailable: false));
    Equal(start.AddSeconds(70), scheduler.NextDue);
    Equal(null, scheduler.Tick(start.AddSeconds(70), false, displayAvailable: false));
    Equal(start.AddSeconds(70), scheduler.NextDue);
    Equal(ReminderKind.Blink, scheduler.Tick(start.AddSeconds(74), false));
    Equal(start.AddSeconds(134), scheduler.NextDue);
}

void LongGapsDiscardStaleReminders()
{
    var scheduler = new Scheduler(EnabledOnly(ReminderKind.Blink), start);
    var wake = start.AddMinutes(2);
    Equal(null, scheduler.Tick(wake, false));
    Equal(wake.AddMinutes(1), scheduler.NextDue);
    Equal(ReminderKind.Blink, scheduler.Tick(wake.AddMinutes(1), false));

    wake = start.AddHours(16);
    Equal(null, scheduler.Tick(wake, false));
    Equal(wake.AddMinutes(1), scheduler.NextDue);
}

void BackwardsClockStartsFresh()
{
    var scheduler = new Scheduler(EnabledOnly(ReminderKind.Blink), start);
    Equal(ReminderKind.Blink, scheduler.Tick(start.AddMinutes(1), false));

    var adjusted = start.AddMinutes(-15);
    Equal(null, scheduler.Tick(adjusted, false));
    Equal(adjusted.AddMinutes(1), scheduler.NextDue);
    Equal(ReminderKind.Blink, scheduler.Tick(adjusted.AddMinutes(1), false));
}

void ReconfigureDetectsInPlaceChanges()
{
    var preferences = EnabledOnly(ReminderKind.Blink, ReminderKind.Distance);
    var scheduler = new Scheduler(preferences, start);
    preferences.Reminders[ReminderKind.Blink].Minutes = 2;
    preferences.ShowCaptions = false;
    scheduler.Reconfigure(preferences, start.AddSeconds(30));

    Equal(start.AddMinutes(1), scheduler.NextDue);
    Equal(ReminderKind.Distance, scheduler.Tick(start.AddMinutes(1), false));
    preferences.Reminders[ReminderKind.Distance].Enabled = false;
    scheduler.Reconfigure(preferences, start.AddMinutes(1));
    Equal(start.AddSeconds(150), scheduler.NextDue);
    Equal(null, scheduler.Tick(start.AddMinutes(2), false));
    Equal(ReminderKind.Blink, scheduler.Tick(start.AddSeconds(150), false));

    preferences.Reminders[ReminderKind.Distance].Enabled = true;
    scheduler.Reconfigure(preferences, start.AddMinutes(3));
    Equal(start.AddMinutes(4), scheduler.NextDue);
    Equal(ReminderKind.Distance, scheduler.Tick(start.AddMinutes(4), false));
}

void ResetRestartsIntervals()
{
    var scheduler = new Scheduler(EnabledOnly(ReminderKind.Blink), start);
    var reset = start.AddSeconds(50);
    scheduler.Reset(reset);
    Equal(reset.AddMinutes(1), scheduler.NextDue);
    Equal(null, scheduler.Tick(start.AddMinutes(1), false));
    Equal(ReminderKind.Blink, scheduler.Tick(reset.AddMinutes(1), false));
}

static void PreferencesRoundTrip() => WithNewPath((path, store) =>
{
    Equal(6, store.Load().DurationSeconds);
    var preferences = new Preferences
    {
        ExitLocked = true,
        PauseInFullscreen = false,
        ReducedMotion = true,
        ShowCaptions = false,
        OnlyWhenActive = false,
        AllDisplays = true,
        DurationSeconds = 14
    };
    preferences.Reminders[ReminderKind.Hands].Enabled = true;
    preferences.Reminders[ReminderKind.Hands].Minutes = 120;

    store.Save(preferences);
    preferences.DurationSeconds = 13;
    store.Save(preferences);

    var loaded = store.Load();
    Equal(true, loaded.ExitLocked);
    Equal(false, loaded.PauseInFullscreen);
    Equal(true, loaded.ReducedMotion);
    Equal(false, loaded.ShowCaptions);
    Equal(false, loaded.OnlyWhenActive);
    Equal(true, loaded.AllDisplays);
    Equal(13, loaded.DurationSeconds);
    foreach (var (kind, rule) in preferences.Reminders)
    {
        Equal(rule.Enabled, loaded.Reminders[kind].Enabled);
        Equal(rule.Minutes, loaded.Reminders[kind].Minutes);
    }

    Equal(1, Directory.GetFiles(Path.GetDirectoryName(path)!).Length);
});

static void PartialPreferencesKeepDefaults() => WithNewPath((path, store) =>
{
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, """
        {
          "durationSeconds": 999,
          "reminders": {
            "bLiNk": { "enabled": false },
            "distance": { "minutes": -5 },
            "posture": null,
            "futureKind": "future format"
          }
        }
        """, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

    var preferences = store.Load();
    Equal(15, preferences.DurationSeconds);
    Equal(true, preferences.OnlyWhenActive);
    Equal(Enum.GetValues<ReminderKind>().Length, preferences.Reminders.Count);
    Equal(false, preferences.Reminders[ReminderKind.Blink].Enabled);
    Equal(10, preferences.Reminders[ReminderKind.Blink].Minutes);
    Equal(true, preferences.Reminders[ReminderKind.Distance].Enabled);
    Equal(1, preferences.Reminders[ReminderKind.Distance].Minutes);
    Equal(30, preferences.Reminders[ReminderKind.Posture].Minutes);
    Equal(1, Directory.GetFiles(Path.GetDirectoryName(path)!).Length);
});

static void CorruptionIsBackedUp() => WithNewPath((path, store) =>
{
    var directory = Path.GetDirectoryName(path)!;
    Directory.CreateDirectory(directory);
    foreach (var corrupt in new[] { "{incomplete", "null", "{\"durationSeconds\":\"bad value\"}" })
    {
        File.WriteAllText(path, corrupt);
        Equal(6, store.Load().DurationSeconds);
        var backup = Directory.GetFiles(directory, "*.corrupt").Single();
        Equal(corrupt, File.ReadAllText(backup));
        Equal(corrupt, File.ReadAllText(path));
        File.Delete(backup);
    }

    store.Save(new Preferences { DurationSeconds = 12 });
    Equal(12, store.Load().DurationSeconds);
});

static void FailedReplacementKeepsPreviousFile() => WithNewPath((path, store) =>
{
    store.Save(new Preferences { DurationSeconds = 11 });

    if (OperatingSystem.IsWindows())
    {
        using var lockedFile = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        try
        {
            store.Save(new Preferences { DurationSeconds = 8 });
            throw new InvalidOperationException("Expected a sharing violation for the locked settings file.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Equal(11, store.Load().DurationSeconds);
            Equal(1, Directory.GetFiles(Path.GetDirectoryName(path)!).Length);
        }
    }

    store.Save(new Preferences { DurationSeconds = 8 });
    Equal(8, store.Load().DurationSeconds);
});

static Preferences EnabledOnly(params ReminderKind[] enabled)
{
    var preferences = new Preferences();
    foreach (var (kind, rule) in preferences.Reminders)
    {
        rule.Enabled = enabled.Contains(kind);
        rule.Minutes = 1;
    }

    return preferences;
}

static void WithNewPath(Action<string, PreferenceStore> run)
{
    var directory = Directory.CreateTempSubdirectory("wellbeing-tests-");
    try
    {
        var path = Path.Combine(directory.FullName, "settings", "preferences.json");
        run(path, new PreferenceStore(path));
    }
    finally
    {
        directory.Delete(recursive: true);
    }
}

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new InvalidOperationException($"Expected {expected}, got {actual}.");
}
