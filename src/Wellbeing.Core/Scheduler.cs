namespace Wellbeing.Core;

/// <summary>Maintains reminder deadlines for a periodically polled app.</summary>
public sealed class Scheduler
{
    private static readonly TimeSpan MinimumSpacing = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan LongPollGap = TimeSpan.FromMinutes(2);
    private static readonly ReminderKind[] ReminderKinds = Enum.GetValues<ReminderKind>();

    private readonly Dictionary<ReminderKind, Timer> timers = [];
    private DateTimeOffset lastPoll;
    private DateTimeOffset? nextAllowed;
    private bool isSuspended;

    public Scheduler(Preferences preferences, DateTimeOffset now)
    {
        lastPoll = now;
        Reconfigure(preferences, now);
    }

    public DateTimeOffset? NextDue
    {
        get
        {
            if (isSuspended || timers.Count == 0)
                return null;

            var earliest = timers.Values.Min(timer => timer.Due);
            return nextAllowed is { } allowed && allowed > earliest ? allowed : earliest;
        }
    }

    public void Reconfigure(Preferences preferences, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(preferences);

        foreach (var kind in ReminderKinds)
        {
            var rule = preferences.RuleFor(kind);
            if (!rule.Enabled)
            {
                timers.Remove(kind);
                continue;
            }

            var interval = TimeSpan.FromMinutes(rule.Minutes);
            if (!timers.TryGetValue(kind, out var timer) || timer.Interval != interval)
                timers[kind] = new Timer(interval, now + interval);
        }
    }

    /// <summary>Polls the current state. A gap of two minutes or a backwards clock jump restarts all intervals.</summary>
    public ReminderKind? Tick(DateTimeOffset now, bool suspended, bool displayAvailable = true)
    {
        var wasSuspended = isSuspended;
        isSuspended = suspended;
        var pollGap = now - lastPoll;
        lastPoll = now;

        if (suspended)
            return null;

        if (wasSuspended || pollGap < TimeSpan.Zero || pollGap >= LongPollGap)
        {
            Reset(now);
            return null;
        }

        // Previews occupy the display, but must not block resume or consume a deadline.
        if (!displayAvailable || now < nextAllowed)
            return null;

        // Select the oldest pending deadline. Enum order gives ties a stable order.
        ReminderKind? next = null;
        var oldest = now;
        foreach (var kind in ReminderKinds)
        {
            if (!timers.TryGetValue(kind, out var timer) || timer.Due > now)
                continue;

            if (next is null || timer.Due < oldest)
            {
                next = kind;
                oldest = timer.Due;
            }
        }

        if (next is { } reminder)
        {
            var timer = timers[reminder];
            timer.Due = now + timer.Interval;
            nextAllowed = now + MinimumSpacing;
        }

        return next;
    }

    public void Reset(DateTimeOffset now)
    {
        foreach (var timer in timers.Values)
            timer.Due = now + timer.Interval;

        lastPoll = now;
        nextAllowed = null;
    }

    private sealed class Timer(TimeSpan interval, DateTimeOffset due)
    {
        public TimeSpan Interval { get; } = interval;
        public DateTimeOffset Due { get; set; } = due;
    }
}
