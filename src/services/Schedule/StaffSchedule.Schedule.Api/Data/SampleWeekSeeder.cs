using Microsoft.EntityFrameworkCore;
using StaffSchedule.Shared.Clients;
using StaffSchedule.Shared.Domain;
using StaffSchedule.Shared.Security;

namespace StaffSchedule.Schedule.Api.Data;

/// <summary>
/// Seeds the current week with the exact roster from the sample weekly schedule so the
/// app has real data on first run. Employees live in another service, so this resolves
/// them over HTTP using a short-lived system token.
/// </summary>
public class SampleWeekSeeder(
    ScheduleDbContext db,
    EmployeeServiceClient employees,
    JwtTokenFactory tokens,
    ILogger<SampleWeekSeeder> logger)
{
    private static readonly TimeOnly MorningEnd = new(15, 0);   // 3:00 PM
    private static readonly TimeOnly EveningEnd = new(22, 30);  // 10:30 PM

    /// <summary>Morning start time, or null when the person does not work that morning.</summary>
    private record DayPlan(TimeOnly? Morning, TimeOnly? Evening);

    private static DayPlan Off() => new(null, null);
    private static DayPlan Eve(int hour, int minute = 0) => new(null, new TimeOnly(hour, minute));
    private static DayPlan Both(TimeOnly morning, int eveHour, int eveMinute = 0) =>
        new(morning, new TimeOnly(eveHour, eveMinute));

    /// <summary>
    /// The sample grid, keyed by employee code, Monday first.
    /// Read straight off the screenshot: red X = off, times are shift start times.
    /// </summary>
    private static Dictionary<string, DayPlan[]> BuildPlan()
    {
        var t1030 = new TimeOnly(10, 30);
        var t11 = new TimeOnly(11, 0);

        return new Dictionary<string, DayPlan[]>
        {
            // Sushma: 10:30 AM + 5 PM every day except Thursday.
            ["EMP-001"] = [Both(t1030, 17), Both(t1030, 17), Both(t1030, 17), Off(), Both(t1030, 17), Both(t1030, 17), Both(t1030, 17)],

            // Sreeja: Thu-Sun only. Thursday evening starts at 5, the rest at 6.
            ["EMP-002"] = [Off(), Off(), Off(), Both(t11, 17), Both(t11, 18), Both(t11, 18), Both(t11, 18)],

            // Aalam: evenings at 5 PM, off Thursday and Sunday.
            ["EMP-003"] = [Eve(17), Eve(17), Eve(17), Off(), Eve(17), Eve(17), Off()],

            // Ravi: mornings Mon-Fri with evenings, Saturday evening only, Sunday off.
            ["EMP-004"] = [Both(t11, 17), Both(t11, 17), Both(t11, 17), Both(t11, 17), Both(t11, 17), Eve(17), Off()],

            // Sri Krishna: evenings on weekdays, full days at the weekend, Tuesday off.
            ["EMP-005"] = [Eve(17), Off(), Eve(17), Eve(17), Eve(17), Both(t11, 17), Both(t11, 17)],

            // Pavan: Thu-Sat at 6:30 PM, Sunday at 6 PM.
            ["EMP-006"] = [Off(), Off(), Off(), Eve(18, 30), Eve(18, 30), Eve(18, 30), Eve(18)],

            // Anusha: evenings, Thursday off.
            ["EMP-007"] = [Eve(17), Eve(18), Eve(17), Off(), Eve(18), Eve(18), Eve(18)],

            // Swathi: Tuesday plus Fri-Sun, all at her default 5 PM.
            ["EMP-008"] = [Off(), Eve(17), Off(), Off(), Eve(17), Eve(17), Eve(17)],

            // Ashroff: Thu-Sun, mixed 6 and 6:30 PM starts.
            ["EMP-009"] = [Off(), Off(), Off(), Eve(18), Eve(18, 30), Eve(18), Eve(18, 30)],

            // Hari: weekends only, 7 PM.
            ["EMP-010"] = [Off(), Off(), Off(), Off(), Eve(19), Eve(19), Eve(19)],

            // bhoomi: Fri-Sun at her default 6 PM.
            ["EMP-011"] = [Off(), Off(), Off(), Off(), Eve(18), Eve(18), Eve(18)]
        };
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await db.ScheduleEntries.AnyAsync(ct)) return;

        // No HTTP context during startup, so mint a system token for the internal call.
        var (token, _) = tokens.Create(
            Guid.Empty, "system", "Schedule Service", Roles.Admin);

        List<Shared.Contracts.EmployeeDto> roster;
        try
        {
            roster = await employees.GetRosterAsync(ct, token);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex,
                "Could not reach the Employee service to seed the sample week. " +
                "Start the Employee service and restart this one, or seed via POST /schedule/seed-sample-week.");
            return;
        }

        if (roster.Count == 0)
        {
            logger.LogWarning("Employee service returned no roster members; skipping sample week seed.");
            return;
        }

        var byCode = roster.ToDictionary(e => e.Code, StringComparer.OrdinalIgnoreCase);
        var weekStart = WeekCalculator.StartOfWeek(DateOnly.FromDateTime(DateTime.Today));
        var entries = new List<ScheduleEntry>();

        foreach (var (code, week) in BuildPlan())
        {
            if (!byCode.TryGetValue(code, out var employee)) continue;

            for (var dayIndex = 0; dayIndex < WeekCalculator.DaysInWeek; dayIndex++)
            {
                var date = weekStart.AddDays(dayIndex);
                var plan = week[dayIndex];

                if (plan.Morning is { } morningStart)
                {
                    entries.Add(new ScheduleEntry
                    {
                        EmployeeId = employee.Id,
                        WorkDate = date,
                        ShiftType = ShiftType.Morning,
                        StartTime = morningStart,
                        EndTime = MorningEnd
                    });
                }

                if (plan.Evening is { } eveningStart)
                {
                    entries.Add(new ScheduleEntry
                    {
                        EmployeeId = employee.Id,
                        WorkDate = date,
                        ShiftType = ShiftType.Evening,
                        StartTime = eveningStart,
                        EndTime = EveningEnd
                    });
                }
            }
        }

        db.ScheduleEntries.AddRange(entries);
        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Seeded {Count} shifts for the week beginning {WeekStart:yyyy-MM-dd}.",
            entries.Count, weekStart);
    }
}
