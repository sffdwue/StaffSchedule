using System.Security.Claims;
using StaffSchedule.Reporting.Api.Services;
using StaffSchedule.Shared.Domain;

namespace StaffSchedule.Reporting.Api.Endpoints;

public static class ReportEndpoints
{
    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/reports")
            .WithTags("Reports")
            .RequireAuthorization();

        group.MapGet("/timesheet/{employeeId:guid}", async (
            Guid employeeId,
            DateOnly? from,
            DateOnly? to,
            ClaimsPrincipal user,
            HoursReportService reports,
            CancellationToken ct) =>
        {
            if (!CanViewEmployee(user, employeeId)) return Results.Forbid();

            var today = DateOnly.FromDateTime(DateTime.Today);
            var start = from ?? WeekCalculator.StartOfWeek(today);
            var end = to ?? start.AddDays(WeekCalculator.DaysInWeek - 1);

            if (end < start)
                return Results.ValidationProblem(Single(nameof(to), "'to' must be on or after 'from'."));

            var timesheet = await reports.BuildTimesheetAsync(employeeId, start, end, ct);
            return timesheet is null ? Results.NotFound() : Results.Ok(timesheet);
        })
        .WithName("GetTimesheet")
        .WithSummary("Per-employee timesheet in the same layout as the source workbook.");

        group.MapGet("/timesheet/{employeeId:guid}/month", async (
            Guid employeeId,
            int? year,
            int? month,
            ClaimsPrincipal user,
            HoursReportService reports,
            CancellationToken ct) =>
        {
            if (!CanViewEmployee(user, employeeId)) return Results.Forbid();

            if (!TryResolveMonth(year, month, out var range, out var error))
                return Results.ValidationProblem(Single(nameof(month), error));

            var timesheet = await reports.BuildTimesheetAsync(employeeId, range.Start, range.End, ct);
            return timesheet is null ? Results.NotFound() : Results.Ok(timesheet);
        })
        .WithName("GetMonthlyTimesheet")
        .WithSummary("A full calendar month for one employee, matching a workbook tab.");

        group.MapGet("/hours", async (
            DateOnly? from,
            DateOnly? to,
            HoursReportService reports,
            CancellationToken ct) =>
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var start = from ?? WeekCalculator.StartOfWeek(today);
            var end = to ?? start.AddDays(WeekCalculator.DaysInWeek - 1);

            if (end < start)
                return Results.ValidationProblem(Single(nameof(to), "'to' must be on or after 'from'."));

            return Results.Ok(await reports.BuildSummaryAsync(start, end, ct));
        })
        .RequireAuthorization(Policies.AdminOnly)
        .WithName("GetHoursSummary")
        .WithSummary("Working hours for every employee across a date range. Admin only.");

        group.MapGet("/hours/week", async (
            DateOnly? weekStart,
            HoursReportService reports,
            CancellationToken ct) =>
        {
            var target = weekStart ?? DateOnly.FromDateTime(DateTime.Today);
            var start = WeekCalculator.StartOfWeek(target);
            var end = WeekCalculator.EndOfWeek(target);

            return Results.Ok(await reports.BuildSummaryAsync(start, end, ct));
        })
        .RequireAuthorization(Policies.AdminOnly)
        .WithName("GetWeeklyHoursSummary")
        .WithSummary("Working hours for every employee in one Monday-to-Sunday week. Admin only.");

        group.MapGet("/hours/month", async (
            int? year,
            int? month,
            HoursReportService reports,
            CancellationToken ct) =>
        {
            if (!TryResolveMonth(year, month, out var range, out var error))
                return Results.ValidationProblem(Single(nameof(month), error));

            return Results.Ok(await reports.BuildSummaryAsync(range.Start, range.End, ct));
        })
        .RequireAuthorization(Policies.AdminOnly)
        .WithName("GetMonthlyHoursSummary")
        .WithSummary("Working hours for every employee in a calendar month. Admin only.");

        return app;
    }

    /// <summary>Admins see everyone; staff only see their own hours.</summary>
    private static bool CanViewEmployee(ClaimsPrincipal user, Guid employeeId)
    {
        if (user.IsInRole(Roles.Admin)) return true;

        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var callerId) && callerId == employeeId;
    }

    private static bool TryResolveMonth(
        int? year, int? month, out (DateOnly Start, DateOnly End) range, out string error)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var resolvedYear = year ?? today.Year;
        var resolvedMonth = month ?? today.Month;

        if (resolvedMonth is < 1 or > 12)
        {
            range = default;
            error = "Month must be between 1 and 12.";
            return false;
        }

        if (resolvedYear is < 2000 or > 2100)
        {
            range = default;
            error = "Year must be between 2000 and 2100.";
            return false;
        }

        range = WeekCalculator.MonthRange(resolvedYear, resolvedMonth);
        error = string.Empty;
        return true;
    }

    private static Dictionary<string, string[]> Single(string key, string message) =>
        new() { [key] = [message] };
}
