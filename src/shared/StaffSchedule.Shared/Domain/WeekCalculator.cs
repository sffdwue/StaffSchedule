namespace StaffSchedule.Shared.Domain;

/// <summary>
/// Week boundaries for the roster. The sample grid runs Monday through Sunday,
/// so that is the week the whole system uses.
/// </summary>
public static class WeekCalculator
{
    public const DayOfWeek FirstDayOfWeek = DayOfWeek.Monday;
    public const int DaysInWeek = 7;

    /// <summary>The Monday on or before the given date.</summary>
    public static DateOnly StartOfWeek(DateOnly date)
    {
        var offset = ((int)date.DayOfWeek - (int)FirstDayOfWeek + DaysInWeek) % DaysInWeek;
        return date.AddDays(-offset);
    }

    /// <summary>The Sunday on or after the given date.</summary>
    public static DateOnly EndOfWeek(DateOnly date) => StartOfWeek(date).AddDays(DaysInWeek - 1);

    /// <summary>The seven dates of the week containing the given date, Monday first.</summary>
    public static IEnumerable<DateOnly> DaysOfWeek(DateOnly date)
    {
        var start = StartOfWeek(date);
        for (var i = 0; i < DaysInWeek; i++) yield return start.AddDays(i);
    }

    /// <summary>First and last day of the month containing the given date.</summary>
    public static (DateOnly Start, DateOnly End) MonthRange(int year, int month)
    {
        var start = new DateOnly(year, month, 1);
        return (start, start.AddMonths(1).AddDays(-1));
    }
}
