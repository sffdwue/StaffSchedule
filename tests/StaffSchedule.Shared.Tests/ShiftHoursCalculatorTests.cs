using StaffSchedule.Shared.Domain;

namespace StaffSchedule.Shared.Tests;

public class ShiftHoursCalculatorTests
{
    [Theory]
    [InlineData("11.00 AM - 3.00 PM", 4.0)]
    [InlineData("5.00 PM - 10.30 PM", 5.5)]
    [InlineData("6.00 PM - 10.30 PM", 4.5)]
    [InlineData("10.30 AM - 3.00 PM", 4.5)]
    [InlineData("6.30 PM - 10.30 PM", 4.0)]
    [InlineData("7.00 PM - 10.30 PM", 3.5)]
    public void CalculatesHoursForWorkbookCells(string cell, double expected)
    {
        Assert.Equal((decimal)expected, ShiftHoursCalculator.CalculateHours(cell));
    }

    [Theory]
    [InlineData("Off")]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    [InlineData("not a time range")]
    public void TreatsUnparseableCellsAsZero(string? cell)
    {
        // Mirrors the workbook's IFERROR(..., 0).
        Assert.Equal(0m, ShiftHoursCalculator.CalculateHours(cell));
    }

    [Fact]
    public void WrapsShiftsThatRunPastMidnight()
    {
        // The workbook's MOD(..., 1) turns what would be -16 hours into 8.
        var hours = ShiftHoursCalculator.CalculateHours(new TimeOnly(18, 0), new TimeOnly(2, 0));
        Assert.Equal(8m, hours);
    }

    [Fact]
    public void NeverReturnsNegativeHours()
    {
        var hours = ShiftHoursCalculator.CalculateHours(new TimeOnly(22, 30), new TimeOnly(17, 0));
        Assert.True(hours >= 0m);
        Assert.Equal(18.5m, hours);
    }

    [Fact]
    public void HandlesQuarterHourPrecision()
    {
        Assert.Equal(4.25m, ShiftHoursCalculator.CalculateHours(new TimeOnly(11, 0), new TimeOnly(15, 15)));
    }
}
