using StaffSchedule.Shared.Domain;

namespace StaffSchedule.Schedule.Api.Data;

/// <summary>
/// One rostered shift: a person, a date, and which of the two daily slots they cover.
/// A row with IsOff = true is an explicit "not working" marker, which is different from
/// having no row at all (not yet scheduled). Both render as the red X in the grid.
/// </summary>
public class ScheduleEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>References an employee owned by the Employee service. No FK across service boundaries.</summary>
    public Guid EmployeeId { get; set; }

    public DateOnly WorkDate { get; set; }
    public ShiftType ShiftType { get; set; }

    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    public bool IsOff { get; set; }
    public string? Notes { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }

    /// <summary>Hours this shift contributes, using the shared workbook-equivalent formula.</summary>
    public decimal Hours => IsOff ? 0m : ShiftHoursCalculator.CalculateHours(StartTime, EndTime);
}
