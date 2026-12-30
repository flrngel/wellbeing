namespace Wellbeing.Core;

public sealed class Preferences
{
    private int durationSeconds = 6;

    public bool ExitLocked { get; set; }
    public bool PauseInFullscreen { get; set; } = true;
    public bool ReducedMotion { get; set; }
    public bool ShowCaptions { get; set; } = true;
    public bool OnlyWhenActive { get; set; } = true;
    public bool AllDisplays { get; set; }

    public int DurationSeconds
    {
        get => durationSeconds;
        set => durationSeconds = Math.Clamp(value, 3, 15);
    }

    public Dictionary<ReminderKind, ReminderRule> Reminders { get; set; } =
        Enum.GetValues<ReminderKind>().ToDictionary(kind => kind, DefaultRule);

    internal ReminderRule RuleFor(ReminderKind kind) => Reminders.GetValueOrDefault(kind) ?? DefaultRule(kind);

    private static ReminderRule DefaultRule(ReminderKind kind) => kind switch
    {
        ReminderKind.Blink => new() { Enabled = true, Minutes = 10 },
        ReminderKind.Distance => new() { Enabled = true, Minutes = 20 },
        ReminderKind.Posture => new() { Enabled = true, Minutes = 30 },
        ReminderKind.Feet => new() { Enabled = true, Minutes = 35 },
        ReminderKind.Shoulders => new() { Enabled = true, Minutes = 45 },
        ReminderKind.Hands => new() { Minutes = 25 },
        ReminderKind.Stand => new() { Enabled = true, Minutes = 60 },
        ReminderKind.Water => new() { Minutes = 90 },
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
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
