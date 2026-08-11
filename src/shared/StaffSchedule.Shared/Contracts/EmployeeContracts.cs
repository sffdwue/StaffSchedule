using System.ComponentModel.DataAnnotations;
using StaffSchedule.Shared.Domain;

namespace StaffSchedule.Shared.Contracts;

public record EmployeeDto
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string Role { get; init; } = Roles.Staff;
    public bool IsActive { get; init; }
    public bool IsRosterMember { get; init; }
    public DateOnly? HireDate { get; init; }

    /// <summary>Default clock-in for this person's morning shift (Sushma 10:30, most others 11:00).</summary>
    public TimeOnly DefaultMorningStart { get; init; }
    public TimeOnly DefaultMorningEnd { get; init; }

    /// <summary>Default clock-in for this person's evening shift (5:00, 6:00, 6:30 or 7:00 PM).</summary>
    public TimeOnly DefaultEveningStart { get; init; }
    public TimeOnly DefaultEveningEnd { get; init; }

    public int DisplayOrder { get; init; }
}

public record CreateEmployeeRequest
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string FullName { get; init; } = string.Empty;

    [StringLength(20)]
    public string? Code { get; init; }

    [EmailAddress, StringLength(200)]
    public string? Email { get; init; }

    [StringLength(30)]
    public string? Phone { get; init; }

    public string Role { get; init; } = Roles.Staff;
    public bool IsRosterMember { get; init; } = true;
    public DateOnly? HireDate { get; init; }

    public TimeOnly DefaultMorningStart { get; init; } = new(11, 0);
    public TimeOnly DefaultMorningEnd { get; init; } = new(15, 0);
    public TimeOnly DefaultEveningStart { get; init; } = new(17, 0);
    public TimeOnly DefaultEveningEnd { get; init; } = new(22, 30);

    /// <summary>Optional initial password. When omitted the employee gets no login.</summary>
    [StringLength(100, MinimumLength = 6)]
    public string? Password { get; init; }
}

public record UpdateEmployeeRequest
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string FullName { get; init; } = string.Empty;

    [EmailAddress, StringLength(200)]
    public string? Email { get; init; }

    [StringLength(30)]
    public string? Phone { get; init; }

    public string Role { get; init; } = Roles.Staff;
    public bool IsActive { get; init; } = true;
    public bool IsRosterMember { get; init; } = true;
    public DateOnly? HireDate { get; init; }

    public TimeOnly DefaultMorningStart { get; init; }
    public TimeOnly DefaultMorningEnd { get; init; }
    public TimeOnly DefaultEveningStart { get; init; }
    public TimeOnly DefaultEveningEnd { get; init; }

    public int DisplayOrder { get; init; }
}

public record LoginRequest
{
    [Required] public string Username { get; init; } = string.Empty;
    [Required] public string Password { get; init; } = string.Empty;
}

public record LoginResponse
{
    public string Token { get; init; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; init; }
    public Guid EmployeeId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
}

public record ChangePasswordRequest
{
    [Required, StringLength(100, MinimumLength = 6)]
    public string NewPassword { get; init; } = string.Empty;
}
