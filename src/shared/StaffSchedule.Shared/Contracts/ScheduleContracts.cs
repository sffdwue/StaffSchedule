using System.ComponentModel.DataAnnotations;
using StaffSchedule.Shared.Domain;

namespace StaffSchedule.Shared.Contracts;

/// <summary>One rostered shift for one person on one day.</summary>
public record ScheduleEntryDto
{
    public Guid Id { get; init; }
    public Guid EmployeeId { get; init; }
    public DateOnly WorkDate { get; init; }
    public ShiftType ShiftType { get; init; }
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
    public bool IsOff { get; init; }
    public string? Notes { get; init; }
    public decimal Hours { get; init; }
}

/// <summary>Create or overwrite a single cell of the weekly grid.</summary>
public record UpsertScheduleEntryRequest
{
    [Required] public Guid EmployeeId { get; init; }
    [Required] public DateOnly WorkDate { get; init; }
    [Required] public ShiftType ShiftType { get; init; }

    /// <summary>When true the times are ignored and the shift counts as zero hours.</summary>
    public bool IsOff { get; init; }

    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }

    [StringLength(250)] public string? Notes { get; init; }
}

public record BulkUpsertScheduleRequest
{
    [Required] public List<UpsertScheduleEntryRequest> Entries { get; init; } = [];
}

/// <summary>A single shift shown inside a grid cell.</summary>
public record ShiftSlotDto
{
    public Guid EntryId { get; init; }
    public ShiftType ShiftType { get; init; }
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
    public bool IsOff { get; init; }
    public decimal Hours { get; init; }
    public string? Notes { get; init; }

    /// <summary>Short label for the grid, e.g. "10:30 AM" or "6:30 PM".</summary>
    public string Label { get; init; } = string.Empty;
}

/// <summary>One day column for one staff row.</summary>
public record ScheduleDayDto
{
    public DateOnly Date { get; init; }
    public DayOfWeek DayOfWeek { get; init; }
    public ShiftSlotDto? Morning { get; init; }
    public ShiftSlotDto? Evening { get; init; }
    public decimal TotalHours { get; init; }

    /// <summary>False when the person works neither shift — the red X in the sample grid.</summary>
    public bool IsWorking { get; init; }
}

/// <summary>One staff row of the weekly grid.</summary>
public record ScheduleRowDto
{
    public Guid EmployeeId { get; init; }
    public string EmployeeName { get; init; } = string.Empty;
    public string EmployeeCode { get; init; } = string.Empty;
    public int DisplayOrder { get; init; }
    public List<ScheduleDayDto> Days { get; init; } = [];
    public decimal WeeklyHours { get; init; }
}

/// <summary>The whole weekly grid, shaped like the sample screenshot.</summary>
public record WeeklyScheduleDto
{
    public DateOnly WeekStart { get; init; }
    public DateOnly WeekEnd { get; init; }
    public List<ScheduleRowDto> Rows { get; init; } = [];
    public decimal TotalHours { get; init; }
}
