using Microsoft.EntityFrameworkCore;
using StaffSchedule.Schedule.Api.Data;
using StaffSchedule.Schedule.Api.Services;
using StaffSchedule.Shared.Contracts;
using StaffSchedule.Shared.Domain;

namespace StaffSchedule.Schedule.Api.Endpoints;

public static class ScheduleEndpoints
{
    public static IEndpointRouteBuilder MapScheduleEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/schedule")
            .WithTags("Schedule")
            .RequireAuthorization();

        group.MapGet("/week", async (
            DateOnly? weekStart,
            WeeklyScheduleBuilder builder,
            CancellationToken ct) =>
        {
            var target = weekStart ?? DateOnly.FromDateTime(DateTime.Today);
            return Results.Ok(await builder.BuildAsync(target, ct));
        })
        .WithName("GetWeeklySchedule")
        .WithSummary("The Monday-to-Sunday grid. Any date inside the week works; it snaps to Monday.");

        group.MapGet("/entries", async (
            DateOnly? from,
            DateOnly? to,
            Guid? employeeId,
            ScheduleDbContext db,
            CancellationToken ct) =>
        {
            var start = from ?? WeekCalculator.StartOfWeek(DateOnly.FromDateTime(DateTime.Today));
            var end = to ?? start.AddDays(WeekCalculator.DaysInWeek - 1);

            if (end < start)
                return Results.ValidationProblem(Single(nameof(to), "'to' must be on or after 'from'."));

            var query = db.ScheduleEntries.AsNoTracking()
                .Where(e => e.WorkDate >= start && e.WorkDate <= end);

            if (employeeId is { } id) query = query.Where(e => e.EmployeeId == id);

            var entries = await query
                .OrderBy(e => e.WorkDate).ThenBy(e => e.ShiftType)
                .ToListAsync(ct);

            return Results.Ok(entries.Select(ToDto).ToList());
        })
        .WithName("ListScheduleEntries")
        .WithSummary("Raw schedule rows for a date range, optionally filtered to one employee.");

        group.MapPost("/entries", async (
            UpsertScheduleEntryRequest request,
            ScheduleDbContext db,
            CancellationToken ct) =>
        {
            if (!request.IsOff && !IsValidRange(request, out var error))
                return Results.ValidationProblem(Single(nameof(request.StartTime), error));

            var entry = await UpsertAsync(db, request, ct);
            await db.SaveChangesAsync(ct);

            return Results.Ok(ToDto(entry));
        })
        .RequireAuthorization(Policies.AdminOnly)
        .WithName("UpsertScheduleEntry")
        .WithSummary("Creates or replaces one cell of the grid. Admin only.");

        group.MapPost("/entries/bulk", async (
            BulkUpsertScheduleRequest request,
            ScheduleDbContext db,
            CancellationToken ct) =>
        {
            if (request.Entries.Count == 0)
                return Results.ValidationProblem(Single(nameof(request.Entries), "Provide at least one entry."));

            foreach (var item in request.Entries)
            {
                if (!item.IsOff && !IsValidRange(item, out var error))
                    return Results.ValidationProblem(Single(nameof(request.Entries), error));
            }

            var saved = new List<ScheduleEntry>(request.Entries.Count);
            foreach (var item in request.Entries)
            {
                saved.Add(await UpsertAsync(db, item, ct));
            }

            await db.SaveChangesAsync(ct);
            return Results.Ok(saved.Select(ToDto).ToList());
        })
        .RequireAuthorization(Policies.AdminOnly)
        .WithName("BulkUpsertScheduleEntries")
        .WithSummary("Saves many cells in one round trip — used when the grid is edited. Admin only.");

        group.MapDelete("/entries/{id:guid}", async (
            Guid id, ScheduleDbContext db, CancellationToken ct) =>
        {
            var entry = await db.ScheduleEntries.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (entry is null) return Results.NotFound();

            db.ScheduleEntries.Remove(entry);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        })
        .RequireAuthorization(Policies.AdminOnly)
        .WithName("DeleteScheduleEntry")
        .WithSummary("Clears a single shift, leaving the cell unscheduled. Admin only.");

        group.MapDelete("/employees/{employeeId:guid}", async (
            Guid employeeId,
            DateOnly? from,
            ScheduleDbContext db,
            CancellationToken ct) =>
        {
            var query = db.ScheduleEntries.Where(e => e.EmployeeId == employeeId);
            if (from is { } start) query = query.Where(e => e.WorkDate >= start);

            var removed = await query.ExecuteDeleteAsync(ct);
            return Results.Ok(new { employeeId, removed });
        })
        .RequireAuthorization(Policies.AdminOnly)
        .WithName("DeleteEmployeeSchedule")
        .WithSummary("Removes an employee's shifts, e.g. after they leave. Admin only.");

        group.MapPost("/week/copy", async (
            CopyWeekRequest request,
            ScheduleDbContext db,
            CancellationToken ct) =>
        {
            var sourceStart = WeekCalculator.StartOfWeek(request.SourceWeekStart);
            var targetStart = WeekCalculator.StartOfWeek(request.TargetWeekStart);

            if (sourceStart == targetStart)
                return Results.ValidationProblem(Single(nameof(request.TargetWeekStart),
                    "Source and target weeks must be different."));

            var sourceEnd = sourceStart.AddDays(WeekCalculator.DaysInWeek - 1);
            var source = await db.ScheduleEntries.AsNoTracking()
                .Where(e => e.WorkDate >= sourceStart && e.WorkDate <= sourceEnd)
                .ToListAsync(ct);

            if (source.Count == 0)
                return Results.ValidationProblem(Single(nameof(request.SourceWeekStart),
                    $"No shifts found in the week beginning {sourceStart:yyyy-MM-dd}."));

            var offset = targetStart.DayNumber - sourceStart.DayNumber;
            var targetEnd = targetStart.AddDays(WeekCalculator.DaysInWeek - 1);

            if (request.Overwrite)
            {
                await db.ScheduleEntries
                    .Where(e => e.WorkDate >= targetStart && e.WorkDate <= targetEnd)
                    .ExecuteDeleteAsync(ct);
            }

            var existing = request.Overwrite
                ? []
                : await db.ScheduleEntries
                    .Where(e => e.WorkDate >= targetStart && e.WorkDate <= targetEnd)
                    .Select(e => new { e.EmployeeId, e.WorkDate, e.ShiftType })
                    .ToListAsync(ct);

            var existingKeys = existing
                .Select(e => (e.EmployeeId, e.WorkDate, e.ShiftType))
                .ToHashSet();

            var copies = new List<ScheduleEntry>();
            foreach (var entry in source)
            {
                var newDate = entry.WorkDate.AddDays(offset);
                if (existingKeys.Contains((entry.EmployeeId, newDate, entry.ShiftType))) continue;

                copies.Add(new ScheduleEntry
                {
                    EmployeeId = entry.EmployeeId,
                    WorkDate = newDate,
                    ShiftType = entry.ShiftType,
                    StartTime = entry.StartTime,
                    EndTime = entry.EndTime,
                    IsOff = entry.IsOff,
                    Notes = entry.Notes
                });
            }

            db.ScheduleEntries.AddRange(copies);
            await db.SaveChangesAsync(ct);

            return Results.Ok(new
            {
                sourceWeekStart = sourceStart,
                targetWeekStart = targetStart,
                copied = copies.Count,
                skipped = source.Count - copies.Count
            });
        })
        .RequireAuthorization(Policies.AdminOnly)
        .WithName("CopyWeek")
        .WithSummary("Copies a whole week's roster onto another week. Admin only.");

        return app;
    }

    private static async Task<ScheduleEntry> UpsertAsync(
        ScheduleDbContext db, UpsertScheduleEntryRequest request, CancellationToken ct)
    {
        var entry = await db.ScheduleEntries.FirstOrDefaultAsync(
            e => e.EmployeeId == request.EmployeeId
                 && e.WorkDate == request.WorkDate
                 && e.ShiftType == request.ShiftType, ct);

        if (entry is null)
        {
            entry = new ScheduleEntry
            {
                EmployeeId = request.EmployeeId,
                WorkDate = request.WorkDate,
                ShiftType = request.ShiftType
            };
            db.ScheduleEntries.Add(entry);
        }
        else
        {
            entry.UpdatedAt = DateTimeOffset.UtcNow;
        }

        entry.StartTime = request.StartTime;
        entry.EndTime = request.EndTime;
        entry.IsOff = request.IsOff;
        entry.Notes = request.Notes;

        return entry;
    }

    private static bool IsValidRange(UpsertScheduleEntryRequest request, out string error)
    {
        if (request.StartTime == request.EndTime)
        {
            error = "A working shift must have a start time different from its end time.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    private static ScheduleEntryDto ToDto(ScheduleEntry e) => new()
    {
        Id = e.Id,
        EmployeeId = e.EmployeeId,
        WorkDate = e.WorkDate,
        ShiftType = e.ShiftType,
        StartTime = e.StartTime,
        EndTime = e.EndTime,
        IsOff = e.IsOff,
        Notes = e.Notes,
        Hours = e.Hours
    };

    private static Dictionary<string, string[]> Single(string key, string message) =>
        new() { [key] = [message] };
}

public record CopyWeekRequest
{
    public DateOnly SourceWeekStart { get; init; }
    public DateOnly TargetWeekStart { get; init; }

    /// <summary>When true, shifts already in the target week are deleted first.</summary>
    public bool Overwrite { get; init; }
}
