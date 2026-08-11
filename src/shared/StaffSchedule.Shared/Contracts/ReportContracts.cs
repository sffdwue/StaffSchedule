namespace StaffSchedule.Shared.Contracts;

/// <summary>
/// One row of the per-employee timesheet — the same shape as a row in the
/// Sample-PTSheet workbook (Date, Day, Morning, Evening, Morning Hours, Evening Hours).
/// </summary>
public record TimesheetRowDto
{
    public DateOnly Date { get; init; }
    public string Day { get; init; } = string.Empty;

    /// <summary>Workbook-style text, e.g. "11.00 AM - 3.00 PM" or "Off".</summary>
    public string Morning { get; init; } = OffText;
    public string Evening { get; init; } = OffText;

    public decimal MorningHours { get; init; }
    public decimal EveningHours { get; init; }
    public decimal DayTotal { get; init; }

    public const string OffText = "Off";
}

/// <summary>A full timesheet for one employee over a date range, with workbook-style totals.</summary>
public record TimesheetDto
{
    public Guid EmployeeId { get; init; }
    public string EmployeeName { get; init; } = string.Empty;
    public DateOnly PeriodStart { get; init; }
    public DateOnly PeriodEnd { get; init; }
    public string PeriodLabel { get; init; } = string.Empty;

    public List<TimesheetRowDto> Rows { get; init; } = [];

    /// <summary>Matches the "Total" row of the workbook.</summary>
    public decimal TotalMorningHours { get; init; }
    public decimal TotalEveningHours { get; init; }

    /// <summary>Matches the "Combined Total" row of the workbook.</summary>
    public decimal CombinedTotal { get; init; }

    public int DaysWorked { get; init; }
}

/// <summary>One line of the "hours by employee" summary table.</summary>
public record EmployeeHoursDto
{
    public Guid EmployeeId { get; init; }
    public string EmployeeName { get; init; } = string.Empty;
    public string EmployeeCode { get; init; } = string.Empty;
    public decimal MorningHours { get; init; }
    public decimal EveningHours { get; init; }
    public decimal TotalHours { get; init; }
    public int DaysWorked { get; init; }
    public int ShiftsWorked { get; init; }
}

/// <summary>Hours for every employee over a period, plus the company-wide total.</summary>
public record HoursSummaryDto
{
    public DateOnly PeriodStart { get; init; }
    public DateOnly PeriodEnd { get; init; }
    public string PeriodLabel { get; init; } = string.Empty;
    public List<EmployeeHoursDto> Employees { get; init; } = [];
    public decimal GrandTotalHours { get; init; }
    public decimal GrandTotalMorningHours { get; init; }
    public decimal GrandTotalEveningHours { get; init; }
}
