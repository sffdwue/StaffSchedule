using Microsoft.EntityFrameworkCore;
using StaffSchedule.Schedule.Api.Data;
using StaffSchedule.Shared.Clients;
using StaffSchedule.Shared.Contracts;
using StaffSchedule.Shared.Domain;

namespace StaffSchedule.Schedule.Api.Services;

/// <summary>
/// Assembles the Monday-to-Sunday grid: one row per rostered employee, seven day
/// columns, each holding an optional morning and evening shift.
/// </summary>
public class WeeklyScheduleBuilder(ScheduleDbContext db, EmployeeServiceClient employees)
{
    public async Task<WeeklyScheduleDto> BuildAsync(DateOnly anyDayInWeek, CancellationToken ct = default)
    {
        var weekStart = WeekCalculator.StartOfWeek(anyDayInWeek);
        var weekEnd = WeekCalculator.EndOfWeek(anyDayInWeek);

        var roster = await employees.GetRosterAsync(ct);

        var entries = await db.ScheduleEntries.AsNoTracking()
            .Where(e => e.WorkDate >= weekStart && e.WorkDate <= weekEnd)
            .ToListAsync(ct);

        var byEmployee = entries
            .GroupBy(e => e.EmployeeId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var rows = new List<ScheduleRowDto>(roster.Count);

        foreach (var employee in roster.OrderBy(e => e.DisplayOrder).ThenBy(e => e.FullName))
        {
            var employeeEntries = byEmployee.GetValueOrDefault(employee.Id, []);
            var days = new List<ScheduleDayDto>(WeekCalculator.DaysInWeek);

            foreach (var date in WeekCalculator.DaysOfWeek(weekStart))
            {
                var morning = employeeEntries
                    .FirstOrDefault(e => e.WorkDate == date && e.ShiftType == ShiftType.Morning);
                var evening = employeeEntries
                    .FirstOrDefault(e => e.WorkDate == date && e.ShiftType == ShiftType.Evening);

                var morningSlot = ToSlot(morning);
                var eveningSlot = ToSlot(evening);

                days.Add(new ScheduleDayDto
                {
                    Date = date,
                    DayOfWeek = date.DayOfWeek,
                    Morning = morningSlot,
                    Evening = eveningSlot,
                    TotalHours = (morningSlot?.Hours ?? 0m) + (eveningSlot?.Hours ?? 0m),
                    IsWorking = morningSlot is { IsOff: false } || eveningSlot is { IsOff: false }
                });
            }

            rows.Add(new ScheduleRowDto
            {
                EmployeeId = employee.Id,
                EmployeeName = employee.FullName,
                EmployeeCode = employee.Code,
                DisplayOrder = employee.DisplayOrder,
                Days = days,
                WeeklyHours = days.Sum(d => d.TotalHours)
            });
        }

        return new WeeklyScheduleDto
        {
            WeekStart = weekStart,
            WeekEnd = weekEnd,
            Rows = rows,
            TotalHours = rows.Sum(r => r.WeeklyHours)
        };
    }

    private static ShiftSlotDto? ToSlot(ScheduleEntry? entry)
    {
        if (entry is null) return null;

        return new ShiftSlotDto
        {
            EntryId = entry.Id,
            ShiftType = entry.ShiftType,
            StartTime = entry.StartTime,
            EndTime = entry.EndTime,
            IsOff = entry.IsOff,
            Hours = entry.Hours,
            Notes = entry.Notes,
            Label = entry.IsOff
                ? "Off"
                : new ShiftTimeRange(entry.StartTime, entry.EndTime).ToShortLabel()
        };
    }
}
