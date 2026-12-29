namespace PasswordReminder;

internal enum Level { Daily, Weekly, Monthly, Quarterly }

/// <summary>Spacing rules. Pure functions: no clock, no I/O.</summary>
internal static class Schedule
{
    /// <summary>From this many wrong attempts on one reminder, go back one level.</summary>
    public const int FailuresBeforeStepBack = 3;

    /// <summary>The first reminder comes soon after enrolling, while a mistake is still easy to fix.</summary>
    public static readonly TimeSpan FirstReminderDelay = TimeSpan.FromMinutes(10);

    /// <summary>Successes in a row needed to leave a level; null for the last one.</summary>
    public static int? SuccessesToAdvance(Level level) => level switch
    {
        Level.Daily => 7,
        Level.Weekly => 4,
        Level.Monthly => 3,
        _ => null,
    };

    public static State Enroll(string fingerprint, DateTime now, int reminderHour) => new()
    {
        Fingerprint = fingerprint,
        NextDue = now + FirstReminderDelay,
        ReminderHour = reminderHour,
    };

    public static State AfterSuccess(State state, DateTime now)
    {
        Level level = state.Level;
        int streak = state.Streak + 1;

        if (state.FailedAttempts >= FailuresBeforeStepBack)
        {
            level = level == Level.Daily ? Level.Daily : level - 1;
            streak = 0;
        }
        else if (streak >= SuccessesToAdvance(level))
        {
            level++;
            streak = 0;
        }

        return state with
        {
            Level = level,
            Streak = streak,
            FailedAttempts = 0,
            NextDue = NextDate(level, now.Date).AddHours(state.ReminderHour),
        };
    }

    // Whole days at a fixed hour, so that daily reminders do not drift later and later.
    private static DateTime NextDate(Level level, DateTime today) => level switch
    {
        Level.Daily => today.AddDays(1),
        Level.Weekly => today.AddDays(7),
        Level.Monthly => today.AddMonths(1),
        _ => today.AddMonths(3),
    };
}
