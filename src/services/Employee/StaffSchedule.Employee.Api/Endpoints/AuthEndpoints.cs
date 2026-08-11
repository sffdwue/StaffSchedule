using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using StaffSchedule.Employee.Api.Data;
using StaffSchedule.Shared.Contracts;
using StaffSchedule.Shared.Domain;
using StaffSchedule.Shared.Security;

namespace StaffSchedule.Employee.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/auth").WithTags("Authentication");

        group.MapPost("/login", async (
            LoginRequest request,
            EmployeeDbContext db,
            JwtTokenFactory tokens,
            CancellationToken ct) =>
        {
            var account = await db.UserAccounts
                .Include(u => u.Employee)
                .FirstOrDefaultAsync(u => u.Username == request.Username, ct);

            // Same response for unknown user and wrong password, so the endpoint does not
            // reveal which usernames exist.
            if (account is null || !account.IsActive || !account.Employee.IsActive ||
                !PasswordHasher.Verify(request.Password, account.PasswordHash))
            {
                return Results.Problem(
                    title: "Invalid credentials",
                    detail: "The username or password is incorrect.",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            var (token, expiresAt) = tokens.Create(
                account.EmployeeId, account.Username, account.Employee.FullName, account.Employee.Role);

            account.LastLoginAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);

            return Results.Ok(new LoginResponse
            {
                Token = token,
                ExpiresAt = expiresAt,
                EmployeeId = account.EmployeeId,
                FullName = account.Employee.FullName,
                Role = account.Employee.Role
            });
        })
        .AllowAnonymous()
        .WithName("Login")
        .WithSummary("Exchange a username and password for a JWT access token.");

        group.MapGet("/me", async (ClaimsPrincipal user, EmployeeDbContext db, CancellationToken ct) =>
        {
            if (!TryGetEmployeeId(user, out var employeeId))
                return Results.Unauthorized();

            var employee = await db.Employees.AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == employeeId, ct);

            return employee is null ? Results.NotFound() : Results.Ok(employee.ToDto());
        })
        .RequireAuthorization()
        .WithName("GetCurrentUser")
        .WithSummary("Returns the employee record for the signed-in user.");

        group.MapPost("/change-password/{employeeId:guid}", async (
            Guid employeeId,
            ChangePasswordRequest request,
            ClaimsPrincipal user,
            EmployeeDbContext db,
            CancellationToken ct) =>
        {
            if (!TryGetEmployeeId(user, out var callerId))
                return Results.Unauthorized();

            // Staff may only change their own password; admins may change anyone's.
            var isAdmin = user.IsInRole(Roles.Admin);
            if (!isAdmin && callerId != employeeId)
                return Results.Forbid();

            var account = await db.UserAccounts.FirstOrDefaultAsync(u => u.EmployeeId == employeeId, ct);
            if (account is null) return Results.NotFound();

            account.PasswordHash = PasswordHasher.Hash(request.NewPassword);
            await db.SaveChangesAsync(ct);

            return Results.NoContent();
        })
        .RequireAuthorization()
        .WithName("ChangePassword")
        .WithSummary("Sets a new password for an employee.");

        return app;
    }

    private static bool TryGetEmployeeId(ClaimsPrincipal user, out Guid employeeId)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out employeeId);
    }
}
