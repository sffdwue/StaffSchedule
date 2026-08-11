namespace StaffSchedule.Shared.Domain;

/// <summary>
/// The single source of truth for turning a shift into billable hours.
///
/// This is a direct port of the workbook formula:
///   =IFERROR(MOD(TIMEVALUE(end) - TIMEVALUE(start), 1), 0)
///
/// The MOD(..., 1) is what makes a shift that runs past midnight wrap correctly
/// instead of going negative; the IFERROR is what makes "Off" count as zero.
/// </summary>
public static class ShiftHoursCalculator
{
    private const int MinutesPerDay = 24 * 60;

    /// <summary>Hours between two clock times, wrapping past midnight. Never negative.</summary>
    public static decimal CalculateHours(TimeOnly start, TimeOnly end)
    {
        var minutes = (int)(end.ToTimeSpan() - start.ToTimeSpan()).TotalMinutes;

        // Equivalent of Excel's MOD(x, 1): a 6 PM - 2 AM shift is 8 hours, not -16.
        minutes = ((minutes % MinutesPerDay) + MinutesPerDay) % MinutesPerDay;

        return Math.Round(minutes / 60m, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Hours for a shift range.</summary>
    public static decimal CalculateHours(ShiftTimeRange range) =>
        CalculateHours(range.Start, range.End);

    /// <summary>
    /// Hours for a workbook-style cell such as "5.00 PM - 10.30 PM".
    /// Anything unparseable ("Off", blank) yields zero, exactly like the sheet.
    /// </summary>
    public static decimal CalculateHours(string? workbookCell) =>
        ShiftTimeRange.TryParse(workbookCell, out var range) ? CalculateHours(range) : 0m;
}
