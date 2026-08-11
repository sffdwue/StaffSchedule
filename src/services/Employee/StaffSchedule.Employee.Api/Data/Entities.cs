using StaffSchedule.Shared.Domain;

namespace StaffSchedule.Employee.Api.Data;

/// <summary>A member of staff. Owned by the Employee service.</summary>
public class Employee
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Human-friendly identifier such as EMP-001.</summary>
    public string Code { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }

    public string Role { get; set; } = Roles.Staff;
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// False for office/admin accounts that should not appear as a row in the weekly
    /// schedule grid. Rostered staff are true.
    /// </summary>
    public bool IsRosterMember { get; set; } = true;

    public DateOnly? HireDate { get; set; }

    // Default shift windows for this person. The weekly grid pre-fills new cells from these,
    // which is how "Sushma 10:30 AM" and "everyone else 11:00 AM" is captured.
    public TimeOnly DefaultMorningStart { get; set; } = new(11, 0);
    public TimeOnly DefaultMorningEnd { get; set; } = new(15, 0);
    public TimeOnly DefaultEveningStart { get; set; } = new(17, 0);
    public TimeOnly DefaultEveningEnd { get; set; } = new(22, 30);

    /// <summary>Controls row order in the weekly grid.</summary>
    public int DisplayOrder { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }

    public UserAccount? UserAccount { get; set; }
}

/// <summary>Login credentials for an employee. Not every employee needs one.</summary>
public class UserAccount
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? LastLoginAt { get; set; }

    public Employee Employee { get; set; } = null!;
}
