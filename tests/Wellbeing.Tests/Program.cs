using System.Text;
using Wellbeing.Core;

var start = new DateTimeOffset(2026, 1, 10, 9, 0, 0, TimeSpan.Zero);
var tests = new (string Name, Action Run)[]
{
    (nameof(DefaultsAndRanges), DefaultsAndRanges),
    (nameof(RotateWithoutRepeats), RotateWithoutRepeats),
    (nameof(RotationHandlesChanges), RotationHandlesChanges),
    (nameof(BulkSelectionSpreadsCategories), BulkSelectionSpreadsCategories),
    (nameof(ChangingSelectionKeepsProgress), ChangingSelectionKeepsProgress),
    (nameof(UpgradingPreservesSchedule), UpgradingPreservesSchedule),
    (nameof(BoundariesAndDisabledReminders), BoundariesAndDisabledReminders),
    (nameof(SpacingAndFairness), SpacingAndFairness),
    (nameof(SpacingUsesDeliveryTime), SpacingUsesDeliveryTime),
    (nameof(SuspensionStartsFresh), SuspensionStartsFresh),
    (nameof(AutomaticPausesKeepRotationProgress), AutomaticPausesKeepRotationProgress),
    (nameof(AutomaticPausesKeepIndividualDeadlines), AutomaticPausesKeepIndividualDeadlines),
    (nameof(HardSuspensionOverridesAutomaticPauses), HardSuspensionOverridesAutomaticPauses),
    (nameof(PreviewDefersOnlyDelivery), PreviewDefersOnlyDelivery),
    (nameof(LongGapsDiscardStaleReminders), LongGapsDiscardStaleReminders),
    (nameof(BackwardsClockStartsFresh), BackwardsClockStartsFresh),
    (nameof(ReconfigureDetectsInPlaceChanges), ReconfigureDetectsInPlaceChanges),
    (nameof(ResetRestartsIntervals), ResetRestartsIntervals),
    (nameof(PreferencesRoundTrip), PreferencesRoundTrip),
    (nameof(PartialPreferencesKeepDefaults), PartialPreferencesKeepDefaults),
    (nameof(CorruptionIsBackedUp), CorruptionIsBackedUp),
    (nameof(CorruptionDoesNotMultiplyBackups), CorruptionDoesNotMultiplyBackups),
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
    Equal(36, preferences.Reminders.Count);
    Equal(19, preferences.Reminders.Values.Count(r => r.Enabled));
    Equal(true, preferences.RotateReminders);
    Equal(10, preferences.RotationMinutes);
    preferences.RotationMinutes = 0;
    Equal(1, preferences.RotationMinutes);
    preferences.RotationMinutes = 500;
    Equal(240, preferences.RotationMinutes);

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

void RotateWithoutRepeats()
{
    var settings = new Preferences { RotationMinutes = 1 };
    foreach (var rule in settings.Reminders.Values) rule.Enabled = true;
    var scheduler = new Scheduler(settings, start);
    var seen = new HashSet<ReminderKind>();
    string? previous = null;
    for (int i = 1; i <= settings.Reminders.Count; i++)
    {
        var next = start.AddMinutes(i);
        Equal(next, scheduler.NextDue);
        Equal(null, scheduler.Tick(next.AddTicks(-1), false));
        var kind = scheduler.Tick(next, false)!.Value;
        Equal(true, seen.Add(kind));
        if (i <= 30) Equal(false, Cue.Get(kind).Group == previous);
        previous = Cue.Get(kind).Group;
        scheduler.Reconfigure(settings, next);
    }
    Equal(36, seen.Count);
    Equal(ReminderKind.Blink, scheduler.Tick(start.AddMinutes(37), false));
}

void BulkSelectionSpreadsCategories()
{
    var settings = new Preferences { RotationMinutes = 1 };
    var scheduler = new Scheduler(settings, start);
    foreach (var rule in settings.Reminders.Values) rule.Enabled = true;
    scheduler.Reconfigure(settings, start.AddSeconds(15));
    Equal(start.AddMinutes(1), scheduler.NextDue);
    var history = new List<ReminderKind>();
    for (var i = 1; i <= 72; i++)
    {
        var kind = scheduler.Tick(start.AddMinutes(i), false)!.Value;
        if (history.Count > 0 && Cue.Get(history[^1]).Group == Cue.Get(kind).Group)
            throw new InvalidOperationException($"Repeated {Cue.Get(kind).Group} at turn {i}.");
        history.Add(kind);
    }
    Equal(36, history.Take(36).Distinct().Count());
    Equal(true, history.Take(36).SequenceEqual(history.Skip(36)));
}

void ChangingSelectionKeepsProgress()
{
    var settings = new Preferences { RotationMinutes = 1 };
    var scheduler = new Scheduler(settings, start);
    var seen = new HashSet<ReminderKind>();
    for (int i = 1; i <= 36; i++)
    {
        if (i == 9)
        {
            foreach (var rule in settings.Reminders.Values) rule.Enabled = true;
            scheduler.Reconfigure(settings, start.AddMinutes(8).AddSeconds(10));
        }
        Equal(true, seen.Add(scheduler.Tick(start.AddMinutes(i), false)!.Value));
    }
}

void RotationHandlesChanges()
{
    var settings = EnabledOnly(ReminderKind.HeadBack, ReminderKind.Feet, ReminderKind.Walk);
    settings.RotateReminders = true;
    settings.RotationMinutes = 1;
    var scheduler = new Scheduler(settings, start);
    Equal(ReminderKind.HeadBack, scheduler.Tick(start.AddMinutes(1), false));
    settings.Reminders[ReminderKind.Feet].Enabled = false;
    scheduler.Reconfigure(settings, start.AddSeconds(98));
    Equal(start.AddMinutes(2), scheduler.NextDue);
    Equal(null, scheduler.Tick(start.AddMinutes(2), false, false));
    Equal(ReminderKind.Walk, scheduler.Tick(start.AddSeconds(125), false));
    Equal(null, scheduler.Tick(start.AddSeconds(156), true));
    Equal(null, scheduler.NextDue);
    scheduler.Tick(start.AddSeconds(170), false);
    Equal(start.AddSeconds(230), scheduler.NextDue);
    Equal(ReminderKind.HeadBack, scheduler.Tick(start.AddSeconds(230), false));
    foreach (var rule in settings.Reminders.Values) rule.Enabled = false;
    scheduler.Reconfigure(settings, start.AddSeconds(235));
    Equal(null, scheduler.NextDue);
    settings.Reminders[ReminderKind.Walk].Enabled = true;
    settings.RotationMinutes = 7;
    scheduler.Reconfigure(settings, start.AddSeconds(240));
    Equal(start.AddMinutes(11), scheduler.NextDue);
    settings.RotateReminders = false;
    scheduler.Reconfigure(settings, start.AddSeconds(250));
    Equal(start.AddSeconds(310), scheduler.NextDue);
}

static void UpgradingPreservesSchedule() => WithNewPath((path, store) =>
{
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, """
        {"exitLocked":true,"durationSeconds":9,"reminders":{"blink":{"enabled":false,"minutes":13},
          "water":{"enabled":true,"minutes":107}}}
        """);
    var upgraded = store.Load();
    Equal(false, upgraded.RotateReminders);
    Equal(9, upgraded.DurationSeconds);
    Equal(true, upgraded.ExitLocked);
    Equal(13, upgraded.Reminders[ReminderKind.Blink].Minutes);
    Equal(false, upgraded.Reminders[ReminderKind.Blink].Enabled);
    Equal(true, upgraded.Reminders[ReminderKind.Water].Enabled);
    Equal(107, upgraded.Reminders[ReminderKind.Water].Minutes);
    Equal(false, upgraded.Reminders.Any(r => r.Key > ReminderKind.Water && r.Value.Enabled));
    store.Save(upgraded);
    Equal(false, store.Load().RotateReminders);
});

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

void AutomaticPausesKeepRotationProgress()
{
    var scheduler = new Scheduler(new Preferences(), start);
    for (int minute = 1; minute <= 14; minute++)
    {
        bool paused = minute is 5 or 6 or 10 or 11;
        var due = scheduler.Tick(start.AddMinutes(minute), false, pauseCountdown: paused);
        if (paused) Equal(null, scheduler.NextDue);
        Equal(minute == 14 ? ReminderKind.Blink : (ReminderKind?)null, due);
    }
    Equal(start.AddMinutes(24), scheduler.NextDue);
}

void AutomaticPausesKeepIndividualDeadlines()
{
    var settings = EnabledOnly(ReminderKind.Feet, ReminderKind.Blink);
    var scheduler = new Scheduler(settings, start);
    scheduler.Tick(start.AddSeconds(50), false, pauseCountdown: true);
    settings.Reminders[ReminderKind.Feet].Minutes = 2;
    scheduler.Reconfigure(settings, start.AddSeconds(80));
    scheduler.Tick(start.AddSeconds(130), false, pauseCountdown: true);
    scheduler.Tick(start.AddSeconds(160), false);
    Equal(start.AddSeconds(170), scheduler.NextDue);
    Equal(ReminderKind.Blink, scheduler.Tick(start.AddSeconds(170), false));
    settings.Reminders[ReminderKind.Blink].Enabled = false;
    scheduler.Reconfigure(settings, start.AddSeconds(171));
    Equal(start.AddSeconds(280), scheduler.NextDue);
}

void HardSuspensionOverridesAutomaticPauses()
{
    var scheduler = new Scheduler(new Preferences { RotationMinutes = 1 }, start);
    scheduler.Tick(start.AddSeconds(40), false, pauseCountdown: true);
    scheduler.Tick(start.AddSeconds(50), true);
    scheduler.Tick(start.AddSeconds(70), false, pauseCountdown: true);
    scheduler.Tick(start.AddSeconds(90), false);
    Equal(start.AddSeconds(150), scheduler.NextDue);
    scheduler.Tick(start.AddSeconds(110), false, pauseCountdown: true);
    scheduler.Tick(start.AddSeconds(300), false);
    Equal(start.AddSeconds(360), scheduler.NextDue);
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
        DurationSeconds = 14,
        RotationMinutes = 17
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
    Equal(17, loaded.RotationMinutes);
    Equal(true, loaded.RotateReminders);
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

static void CorruptionDoesNotMultiplyBackups() => WithNewPath((path, store) =>
{
    var folder = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, "{broken");
    for (int i = 0; i < 3; i++) Equal(6, store.Load().DurationSeconds);
    Equal(1, folder.GetFiles("*.corrupt").Length);
    Equal("{broken", File.ReadAllText(folder.GetFiles("*.corrupt").Single().FullName));
    File.WriteAllText(path, "{other");
    store.Load();
    Equal(2, folder.GetFiles("*.corrupt").Length);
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
    var preferences = new Preferences { RotateReminders = false };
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
