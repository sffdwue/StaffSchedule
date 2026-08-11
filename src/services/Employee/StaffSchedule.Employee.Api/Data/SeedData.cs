using Microsoft.EntityFrameworkCore;
using StaffSchedule.Shared.Domain;
using StaffSchedule.Shared.Security;

namespace StaffSchedule.Employee.Api.Data;

/// <summary>
/// First-run seed. The staff list and their default shift timings are taken straight from
/// the sample weekly schedule: Sushma starts mornings at 10:30, everyone else at 11:00,
/// and evening start times vary between 5:00, 6:00, 6:30 and 7:00 PM.
/// </summary>
public static class SeedData
{
    public const string DefaultStaffPassword = "Password@123";
    public const string DefaultAdminPassword = "Admin@123";

    private static readonly TimeOnly MorningEnd = new(15, 0);   // 3:00 PM
    private static readonly TimeOnly EveningEnd = new(22, 30);  // 10:30 PM

    private record StaffSeed(
        string Code,
        string FullName,
        string Username,
        TimeOnly? MorningStart,
        TimeOnly EveningStart,
        int Order,
        string Role = Roles.Staff);

    // Order matches the rows of the sample grid.
    private static readonly StaffSeed[] Staff =
    [
        new("EMP-001", "Sushma",      "sushma",      new TimeOnly(10, 30), new TimeOnly(17, 0),  1, Roles.Admin),
        new("EMP-002", "Sreeja",      "sreeja",      new TimeOnly(11, 0),  new TimeOnly(18, 0),  2),
        new("EMP-003", "Aalam",       "aalam",       null,                 new TimeOnly(17, 0),  3),
        new("EMP-004", "Ravi",        "ravi",        new TimeOnly(11, 0),  new TimeOnly(17, 0),  4),
        new("EMP-005", "Sri Krishna", "srikrishna",  new TimeOnly(11, 0),  new TimeOnly(17, 0),  5),
        new("EMP-006", "Pavan",       "pavan",       null,                 new TimeOnly(18, 30), 6),
        new("EMP-007", "Anusha",      "anusha",      null,                 new TimeOnly(18, 0),  7),
        new("EMP-008", "Swathi",      "swathi",      null,                 new TimeOnly(17, 0),  8),
        new("EMP-009", "Ashroff",     "ashroff",     null,                 new TimeOnly(18, 30), 9),
        new("EMP-010", "Hari",        "hari",        null,                 new TimeOnly(19, 0), 10),
        new("EMP-011", "bhoomi",      "bhoomi",      null,                 new TimeOnly(18, 0), 11)
    ];

    public static async Task SeedAsync(EmployeeDbContext db, CancellationToken ct = default)
    {
        if (await db.Employees.AnyAsync(ct)) return;

        var employees = new List<Employee>();
        var accounts = new List<UserAccount>();

        foreach (var seed in Staff)
        {
            var employee = new Employee
            {
                Code = seed.Code,
                FullName = seed.FullName,
                Email = $"{seed.Username}@company.local",
                Role = seed.Role,
                IsActive = true,
                IsRosterMember = true,
                DisplayOrder = seed.Order,
                // Staff who never work mornings still get a sensible default window so a
                // manager can drop them into a morning shift without editing times first.
                DefaultMorningStart = seed.MorningStart ?? new TimeOnly(11, 0),
                DefaultMorningEnd = MorningEnd,
                DefaultEveningStart = seed.EveningStart,
                DefaultEveningEnd = EveningEnd
            };

            employees.Add(employee);
            accounts.Add(new UserAccount
            {
                EmployeeId = employee.Id,
                Username = seed.Username,
                PasswordHash = PasswordHasher.Hash(DefaultStaffPassword)
            });
        }

        // A manager login that is not itself a row in the weekly grid.
        var administrator = new Employee
        {
            Code = "ADMIN",
            FullName = "System Administrator",
            Email = "admin@company.local",
            Role = Roles.Admin,
            IsActive = true,
            IsRosterMember = false,
            DisplayOrder = 0
        };
        employees.Add(administrator);
        accounts.Add(new UserAccount
        {
            EmployeeId = administrator.Id,
            Username = "admin",
            PasswordHash = PasswordHasher.Hash(DefaultAdminPassword)
        });

        db.Employees.AddRange(employees);
        db.UserAccounts.AddRange(accounts);
        await db.SaveChangesAsync(ct);
    }
}
