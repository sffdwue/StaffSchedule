using StaffSchedule.Shared.Domain;

namespace StaffSchedule.Shared.Tests;

public class WeekCalculatorTests
{
    [Theory]
    [InlineData("2026-08-10", "2026-08-10")] // Monday stays put
    [InlineData("2026-08-13", "2026-08-10")] // Thursday snaps back
    [InlineData("2026-08-16", "2026-08-10")] // Sunday is the end of that same week
    [InlineData("2026-08-17", "2026-08-17")] // next Monday starts a new week
    public void SnapsToMonday(string input, string expected)
    {
        var start = WeekCalculator.StartOfWeek(DateOnly.Parse(input));
        Assert.Equal(DateOnly.Parse(expected), start);
    }

    [Fact]
    public void WeekRunsMondayToSunday()
    {
        var days = WeekCalculator.DaysOfWeek(new DateOnly(2026, 8, 13)).ToList();

        Assert.Equal(7, days.Count);
        Assert.Equal(DayOfWeek.Monday, days[0].DayOfWeek);
        Assert.Equal(DayOfWeek.Sunday, days[^1].DayOfWeek);
        Assert.Equal(new DateOnly(2026, 8, 16), WeekCalculator.EndOfWeek(new DateOnly(2026, 8, 13)));
    }

    [Theory]
    [InlineData(2026, 2, 28)] // non-leap February
    [InlineData(2024, 2, 29)] // leap February
    [InlineData(2026, 8, 31)]
    public void MonthRangeEndsOnLastDay(int year, int month, int expectedLastDay)
    {
        var (start, end) = WeekCalculator.MonthRange(year, month);

        Assert.Equal(new DateOnly(year, month, 1), start);
        Assert.Equal(expectedLastDay, end.Day);
    }
}
