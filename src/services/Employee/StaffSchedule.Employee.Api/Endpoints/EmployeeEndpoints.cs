using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using StaffSchedule.Employee.Api.Data;
using StaffSchedule.Shared.Contracts;
using StaffSchedule.Shared.Domain;
using StaffSchedule.Shared.Security;

namespace StaffSchedule.Employee.Api.Endpoints;

public static class EmployeeEndpoints
{
    public static IEndpointRouteBuilder MapEmployeeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/employees")
            .WithTags("Employees")
            .RequireAuthorization();

        group.MapGet("/", async (
            EmployeeDbContext db,
            bool? includeInactive,
            bool? rosterOnly,
            CancellationToken ct) =>
        {
            var query = db.Employees.AsNoTracking().AsQueryable();

            if (includeInactive != true) query = query.Where(e => e.IsActive);
            if (rosterOnly == true) query = query.Where(e => e.IsRosterMember);

            var employees = await query
                .OrderBy(e => e.DisplayOrder).ThenBy(e => e.FullName)
                .ToListAsync(ct);

            return Results.Ok(employees.Select(e => e.ToDto()).ToList());
        })
        .WithName("ListEmployees")
        .WithSummary("Lists employees. Use rosterOnly=true for the staff shown in the weekly grid.");

        group.MapGet("/{id:guid}", async (Guid id, EmployeeDbContext db, CancellationToken ct) =>
        {
            var employee = await db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);
            return employee is null ? Results.NotFound() : Results.Ok(employee.ToDto());
        })
        .WithName("GetEmployee");

        group.MapPost("/", async (
            CreateEmployeeRequest request,
            EmployeeDbContext db,
            CancellationToken ct) =>
        {
            if (!TryValidate(request, out var validationErrors))
                return Results.ValidationProblem(validationErrors);

            if (!Roles.All.Contains(request.Role))
                return Results.ValidationProblem(Single(nameof(request.Role), $"Role must be one of: {string.Join(", ", Roles.All)}."));

            var code = string.IsNullOrWhiteSpace(request.Code)
                ? await NextEmployeeCodeAsync(db, ct)
                : request.Code.Trim();

            if (await db.Employees.AnyAsync(e => e.Code == code, ct))
                return Results.ValidationProblem(Single(nameof(request.Code), $"Employee code '{code}' is already in use."));

            var maxOrder = await db.Employees.MaxAsync(e => (int?)e.DisplayOrder, ct) ?? 0;

            var employee = new Data.Employee
            {
                Code = code,
                FullName = request.FullName.Trim(),
                Email = request.Email?.Trim(),
                Phone = request.Phone?.Trim(),
                Role = request.Role,
                IsActive = true,
                IsRosterMember = request.IsRosterMember,
                HireDate = request.HireDate,
                DefaultMorningStart = request.DefaultMorningStart,
                DefaultMorningEnd = request.DefaultMorningEnd,
                DefaultEveningStart = request.DefaultEveningStart,
                DefaultEveningEnd = request.DefaultEveningEnd,
                DisplayOrder = maxOrder + 1
            };

            db.Employees.Add(employee);

            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                var username = BuildUsername(employee.FullName);
                username = await EnsureUniqueUsernameAsync(db, username, ct);

                db.UserAccounts.Add(new UserAccount
                {
                    EmployeeId = employee.Id,
                    Username = username,
                    PasswordHash = PasswordHasher.Hash(request.Password)
                });
            }

            await db.SaveChangesAsync(ct);

            return Results.Created($"/employees/{employee.Id}", employee.ToDto());
        })
        .RequireAuthorization(Policies.AdminOnly)
        .WithName("CreateEmployee")
        .WithSummary("Adds a new employee. Admin only.");

        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateEmployeeRequest request,
            EmployeeDbContext db,
            CancellationToken ct) =>
        {
            if (!TryValidate(request, out var validationErrors))
                return Results.ValidationProblem(validationErrors);

            if (!Roles.All.Contains(request.Role))
                return Results.ValidationProblem(Single(nameof(request.Role), $"Role must be one of: {string.Join(", ", Roles.All)}."));

            var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (employee is null) return Results.NotFound();

            employee.FullName = request.FullName.Trim();
            employee.Email = request.Email?.Trim();
            employee.Phone = request.Phone?.Trim();
            employee.Role = request.Role;
            employee.IsActive = request.IsActive;
            employee.IsRosterMember = request.IsRosterMember;
            employee.HireDate = request.HireDate;
            employee.DefaultMorningStart = request.DefaultMorningStart;
            employee.DefaultMorningEnd = request.DefaultMorningEnd;
            employee.DefaultEveningStart = request.DefaultEveningStart;
            employee.DefaultEveningEnd = request.DefaultEveningEnd;
            if (request.DisplayOrder > 0) employee.DisplayOrder = request.DisplayOrder;
            employee.UpdatedAt = DateTimeOffset.UtcNow;

            await db.SaveChangesAsync(ct);
            return Results.Ok(employee.ToDto());
        })
        .RequireAuthorization(Policies.AdminOnly)
        .WithName("UpdateEmployee")
        .WithSummary("Updates an employee's details and default shift timings. Admin only.");

        group.MapDelete("/{id:guid}", async (
            Guid id,
            bool? permanent,
            EmployeeDbContext db,
            CancellationToken ct) =>
        {
            var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (employee is null) return Results.NotFound();

            if (permanent == true)
            {
                // Hard delete drops the person from the roster entirely. Their historical
                // schedule rows live in the Schedule service and are cleaned up separately.
                db.Employees.Remove(employee);
                await db.SaveChangesAsync(ct);
                return Results.NoContent();
            }

            // Default: deactivate. Keeps past timesheets attributable to a real name.
            employee.IsActive = false;
            employee.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);

            return Results.Ok(employee.ToDto());
        })
        .RequireAuthorization(Policies.AdminOnly)
        .WithName("DeleteEmployee")
        .WithSummary("Deactivates an employee, or removes them outright with permanent=true. Admin only.");

        group.MapPost("/{id:guid}/reactivate", async (Guid id, EmployeeDbContext db, CancellationToken ct) =>
        {
            var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);
            if (employee is null) return Results.NotFound();

            employee.IsActive = true;
            employee.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);

            return Results.Ok(employee.ToDto());
        })
        .RequireAuthorization(Policies.AdminOnly)
        .WithName("ReactivateEmployee");

        return app;
    }

    private static async Task<string> NextEmployeeCodeAsync(EmployeeDbContext db, CancellationToken ct)
    {
        var existing = await db.Employees
            .Where(e => e.Code.StartsWith("EMP-"))
            .Select(e => e.Code)
            .ToListAsync(ct);

        var highest = existing
            .Select(c => int.TryParse(c[4..], out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();

        return $"EMP-{highest + 1:D3}";
    }

    private static string BuildUsername(string fullName) =>
        new string(fullName.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();

    private static async Task<string> EnsureUniqueUsernameAsync(
        EmployeeDbContext db, string baseUsername, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(baseUsername)) baseUsername = "user";

        var candidate = baseUsername;
        var suffix = 1;
        while (await db.UserAccounts.AnyAsync(u => u.Username == candidate, ct))
        {
            candidate = $"{baseUsername}{suffix++}";
        }
        return candidate;
    }

    private static bool TryValidate(object model, out Dictionary<string, string[]> errors)
    {
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(
            model, new ValidationContext(model), results, validateAllProperties: true);

        errors = results
            .SelectMany(r => r.MemberNames.DefaultIfEmpty(string.Empty)
                .Select(m => (Member: m, r.ErrorMessage)))
            .GroupBy(x => x.Member)
            .ToDictionary(g => g.Key, g => g.Select(x => x.ErrorMessage ?? "Invalid value.").ToArray());

        return isValid;
    }

    private static Dictionary<string, string[]> Single(string key, string message) =>
        new() { [key] = [message] };
}
