using StaffSchedule.Shared.Domain;

namespace StaffSchedule.Shared.Tests;

/// <summary>
/// Locks the calculator to the numbers the original Sample-PTSheet workbook produces.
/// The cells below are the July tab verbatim, so if these totals ever drift the port
/// of the Excel formula has broken.
/// </summary>
public class WorkbookParityTests
{
    private record SheetRow(string Day, string Morning, string Evening);

    // July tab of Sample-PTSheet.xlsx, rows 2-9.
    private static readonly SheetRow[] JulySheet =
    [
        new("Friday",    "Off",                "6.00 PM - 10.30 PM"),
        new("Saturday",  "11.00 AM - 3.00 PM", "5.00 PM - 10.30 PM"),
        new("Sunday",    "11.00 AM - 3.00 PM", "5.00 PM - 10.30 PM"),
        new("Monday",    "Off",                "6.00 PM - 10.30 PM"),
        new("Tuesday",   "Off",                "5.00 PM - 10.30 PM"),
        new("Wednesday", "11.00 AM - 3.00 PM", "5.00 PM - 10.30 PM"),
        new("Thursday",  "Off",                "Off"),
        new("Friday",    "11.00 AM - 3.00 PM", "5.00 PM - 10.30 PM")
    ];

    [Fact]
    public void MorningTotalMatchesWorkbook()
    {
        var total = JulySheet.Sum(r => ShiftHoursCalculator.CalculateHours(r.Morning));
        Assert.Equal(16m, total); // =SUM(E2:E9)
    }

    [Fact]
    public void EveningTotalMatchesWorkbook()
    {
        var total = JulySheet.Sum(r => ShiftHoursCalculator.CalculateHours(r.Evening));
        Assert.Equal(36.5m, total); // =SUM(F2:F9)
    }

    [Fact]
    public void CombinedTotalMatchesWorkbook()
    {
        var total = JulySheet.Sum(r =>
            ShiftHoursCalculator.CalculateHours(r.Morning) +
            ShiftHoursCalculator.CalculateHours(r.Evening));

        Assert.Equal(52.5m, total); // =SUM(E2:F9)
    }

    [Fact]
    public void RoundTripsWorkbookTextFormat()
    {
        Assert.True(ShiftTimeRange.TryParse("11.00 AM - 3.00 PM", out var range));
        Assert.Equal("11.00 AM - 3.00 PM", range.ToString());
        Assert.Equal("11:00 AM", range.ToShortLabel());
    }

    [Fact]
    public void ParsesTheEveningRangeUsedThroughoutTheRoster()
    {
        Assert.True(ShiftTimeRange.TryParse("5.00 PM - 10.30 PM", out var range));
        Assert.Equal(new TimeOnly(17, 0), range.Start);
        Assert.Equal(new TimeOnly(22, 30), range.End);
    }
}
