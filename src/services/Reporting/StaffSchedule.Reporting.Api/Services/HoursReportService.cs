using System.Globalization;
using StaffSchedule.Shared.Clients;
using StaffSchedule.Shared.Contracts;
using StaffSchedule.Shared.Domain;

namespace StaffSchedule.Reporting.Api.Services;

/// <summary>
/// Turns rostered shifts into working hours.
///
/// The per-employee timesheet is deliberately the same shape as the Sample-PTSheet
/// workbook: one row per date with a Morning column, an Evening column, hours for each,
/// then Total and Combined Total rows.
/// </summary>
public class HoursReportService(EmployeeServiceClient employees, ScheduleServiceClient schedule)
{
    /// <summary>A timesheet for one employee, matching the workbook layout.</summary>
    public async Task<TimesheetDto?> BuildTimesheetAsync(
        Guid employeeId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var employee = await employees.GetByIdAsync(employeeId, ct);
        if (employee is null) return null;

        var entries = await schedule.GetEntriesAsync(from, to, employeeId, ct);

        var byDate = entries
            .GroupBy(e => e.WorkDate)
            .ToDictionary(g => g.Key, g => g.ToList());

        var rows = new List<TimesheetRowDto>();

        for (var date = from; date <= to; date = date.AddDays(1))
        {
            var dayEntries = byDate.GetValueOrDefault(date, []);

            var morning = dayEntries.FirstOrDefault(e => e.ShiftType == ShiftType.Morning && !e.IsOff);
            var evening = dayEntries.FirstOrDefault(e => e.ShiftType == ShiftType.Evening && !e.IsOff);

            var morningHours = morning is null ? 0m : morning.Hours;
            var eveningHours = evening is null ? 0m : evening.Hours;

            rows.Add(new TimesheetRowDto
            {
                Date = date,
                Day = date.DayOfWeek.ToString(),
                Morning = Describe(morning),
                Evening = Describe(evening),
                MorningHours = morningHours,
                EveningHours = eveningHours,
                DayTotal = morningHours + eveningHours
            });
        }

        return new TimesheetDto
        {
            EmployeeId = employee.Id,
            EmployeeName = employee.FullName,
            PeriodStart = from,
            PeriodEnd = to,
            PeriodLabel = BuildPeriodLabel(from, to),
            Rows = rows,
            TotalMorningHours = rows.Sum(r => r.MorningHours),
            TotalEveningHours = rows.Sum(r => r.EveningHours),
            CombinedTotal = rows.Sum(r => r.DayTotal),
            DaysWorked = rows.Count(r => r.DayTotal > 0)
        };
    }

    /// <summary>Hours for every rostered employee over a period, plus company totals.</summary>
    public async Task<HoursSummaryDto> BuildSummaryAsync(
        DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var roster = await employees.GetRosterAsync(ct);
        var entries = await schedule.GetEntriesAsync(from, to, null, ct);

        var byEmployee = entries
            .Where(e => !e.IsOff)
            .GroupBy(e => e.EmployeeId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var lines = new List<EmployeeHoursDto>(roster.Count);

        foreach (var employee in roster.OrderBy(e => e.DisplayOrder).ThenBy(e => e.FullName))
        {
            var worked = byEmployee.GetValueOrDefault(employee.Id, []);

            var morningHours = worked.Where(e => e.ShiftType == ShiftType.Morning).Sum(e => e.Hours);
            var eveningHours = worked.Where(e => e.ShiftType == ShiftType.Evening).Sum(e => e.Hours);

            lines.Add(new EmployeeHoursDto
            {
                EmployeeId = employee.Id,
                EmployeeName = employee.FullName,
                EmployeeCode = employee.Code,
                MorningHours = morningHours,
                EveningHours = eveningHours,
                TotalHours = morningHours + eveningHours,
                DaysWorked = worked.Select(e => e.WorkDate).Distinct().Count(),
                ShiftsWorked = worked.Count
            });
        }

        return new HoursSummaryDto
        {
            PeriodStart = from,
            PeriodEnd = to,
            PeriodLabel = BuildPeriodLabel(from, to),
            Employees = lines,
            GrandTotalHours = lines.Sum(l => l.TotalHours),
            GrandTotalMorningHours = lines.Sum(l => l.MorningHours),
            GrandTotalEveningHours = lines.Sum(l => l.EveningHours)
        };
    }

    /// <summary>Renders a shift the way the workbook does: "11.00 AM - 3.00 PM" or "Off".</summary>
    private static string Describe(ScheduleEntryDto? entry) =>
        entry is null
            ? TimesheetRowDto.OffText
            : new ShiftTimeRange(entry.StartTime, entry.EndTime).ToString();

    private static string BuildPeriodLabel(DateOnly from, DateOnly to)
    {
        // A whole calendar month gets the month name, like the workbook's tabs.
        if (from.Day == 1 && to == from.AddMonths(1).AddDays(-1))
            return from.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

        return $"{from:dd MMM yyyy} - {to:dd MMM yyyy}";
    }
}
