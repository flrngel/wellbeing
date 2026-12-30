namespace Wellbeing.Core;

/// <summary>Maintains reminder deadlines for a periodically polled app.</summary>
public sealed class Scheduler
{
    private static readonly TimeSpan MinimumSpacing = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan LongPollGap = TimeSpan.FromMinutes(2);
    private static readonly ReminderKind[] ReminderKinds = Enum.GetValues<ReminderKind>();

    private readonly Dictionary<ReminderKind, Timer> timers = [];
    private HashSet<ReminderKind> rotationEnabled = [];
    private readonly Queue<ReminderKind> rotation = new();
    private string? lastGroup;
    private Timer? rotationTimer;
    private DateTimeOffset lastPoll;
    private DateTimeOffset? nextAllowed;
    private bool isSuspended;
    private DateTimeOffset? pausedAt;

    public Scheduler(Preferences preferences, DateTimeOffset now)
    {
        lastPoll = now;
        Reconfigure(preferences, now);
    }

    public DateTimeOffset? NextDue
    {
        get
        {
            if (isSuspended || pausedAt.HasValue || (rotationTimer is null && timers.Count == 0))
                return null;

            var earliest = rotationTimer?.Due ?? timers.Values.Min(timer => timer.Due);
            return nextAllowed is { } allowed && allowed > earliest ? allowed : earliest;
        }
    }

    public void Reconfigure(Preferences preferences, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        // A new interval set while paused must start at resume, like the existing deadlines.
        now = pausedAt ?? now;

        if (preferences.RotateReminders)
        {
            timers.Clear();
            ConfigureRotation(preferences, now);
            return;
        }
        rotation.Clear();
        rotationEnabled.Clear();
        lastGroup = null;
        rotationTimer = null;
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

    private void ConfigureRotation(Preferences preferences, DateTimeOffset now)
    {
        var enabled = Cue.All.Where(c => preferences.RuleFor(c.Kind).Enabled)
            .Select(c => c.Kind).ToHashSet();
        if (!rotationEnabled.SetEquals(enabled))
        {
            // Only the unplayed part of this cycle is eligible, plus newly enabled cues.
            var pending = rotation.Where(enabled.Contains).Union(enabled.Except(rotationEnabled)).ToHashSet();
            rotationEnabled = enabled;
            if (enabled.Count == 0) lastGroup = null;
            ArrangeRound(pending.Count == 0 ? enabled : pending);
        }

        var interval = TimeSpan.FromMinutes(preferences.RotationMinutes);
        if (enabled.Count == 0) rotationTimer = null;
        else if (rotationTimer?.Interval != interval) rotationTimer = new Timer(interval, now + interval);
    }

    private void ArrangeRound(HashSet<ReminderKind> pending)
    {
        // Spread each category evenly over a cycle, including groups of different sizes.
        var ranked = Cue.All.Where(c => pending.Contains(c.Kind))
            .GroupBy(c => c.Group)
            .OrderByDescending(group => group.Any(c => c.Kind == ReminderKind.Blink))
            .SelectMany(group => group.Select((cue, i) => (cue.Kind, Position: (double)i / group.Count())))
            .OrderBy(item => item.Position).Select(item => item.Kind).ToList();
        rotation.Clear();
        var previous = lastGroup;
        while (ranked.Count != 0)
        {
            int i = ranked.FindIndex(kind => Cue.Get(kind).Group != previous);
            if (i < 0) i = 0;
            rotation.Enqueue(ranked[i]);
            previous = Cue.Get(ranked[i]).Group;
            ranked.RemoveAt(i);
        }
    }

    /// <summary>Polls the current state. A gap of two minutes or a backwards clock jump restarts all intervals.</summary>
    public ReminderKind? Tick(DateTimeOffset now, bool suspended, bool displayAvailable = true, bool pauseCountdown = false)
    {
        var wasSuspended = isSuspended;
        isSuspended = suspended;
        var pollGap = now - lastPoll;
        lastPoll = now;

        if (suspended)
        {
            pausedAt = null;
            return null;
        }

        if (wasSuspended || pollGap < TimeSpan.Zero || pollGap >= LongPollGap)
        {
            Reset(now);
            if (pauseCountdown) pausedAt = now;
            return null;
        }

        // Idle and full-screen pauses freeze time. Manual pauses, lock and sleep still reset it.
        if (pauseCountdown)
        {
            pausedAt ??= now;
            return null;
        }
        if (pausedAt is { } paused)
        {
            var delay = now - paused;
            foreach (var timer in timers.Values) timer.Due += delay;
            if (rotationTimer is not null) rotationTimer.Due += delay;
            nextAllowed += delay;
            pausedAt = null;
        }

        // Previews occupy the display, but must not block resume or consume a deadline.
        if (!displayAvailable || now < nextAllowed)
            return null;

        if (rotationTimer is { } cycle)
        {
            if (now < cycle.Due) return null;
            if (rotation.Count == 0) ArrangeRound(rotationEnabled);
            var selected = rotation.Dequeue();
            lastGroup = Cue.Get(selected).Group;
            cycle.Due = now + cycle.Interval;
            nextAllowed = now + MinimumSpacing;
            return selected;
        }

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

        if (rotationTimer is { } cycle) cycle.Due = now + cycle.Interval;
        lastPoll = now;
        nextAllowed = null;
        pausedAt = null;
    }

    private sealed class Timer(TimeSpan interval, DateTimeOffset due)
    {
        public TimeSpan Interval { get; } = interval;
        public DateTimeOffset Due { get; set; } = due;
    }
}
