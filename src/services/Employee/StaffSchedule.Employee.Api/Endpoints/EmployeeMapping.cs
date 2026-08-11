using StaffSchedule.Shared.Contracts;

namespace StaffSchedule.Employee.Api.Endpoints;

public static class EmployeeMapping
{
    public static EmployeeDto ToDto(this Data.Employee e) => new()
    {
        Id = e.Id,
        Code = e.Code,
        FullName = e.FullName,
        Email = e.Email,
        Phone = e.Phone,
        Role = e.Role,
        IsActive = e.IsActive,
        IsRosterMember = e.IsRosterMember,
        HireDate = e.HireDate,
        DefaultMorningStart = e.DefaultMorningStart,
        DefaultMorningEnd = e.DefaultMorningEnd,
        DefaultEveningStart = e.DefaultEveningStart,
        DefaultEveningEnd = e.DefaultEveningEnd,
        DisplayOrder = e.DisplayOrder
    };
}
