namespace StaffSchedule.Shared.Domain;

/// <summary>
/// The two shift slots a staff member can be rostered into on a given day.
/// Mirrors the "Morning" / "Evening" columns of the timesheet workbook.
/// </summary>
public enum ShiftType
{
    Morning = 1,
    Evening = 2
}
