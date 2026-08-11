namespace StaffSchedule.Shared.Domain;

public static class Roles
{
    /// <summary>Full access: manage employees and edit any schedule.</summary>
    public const string Admin = "Admin";

    /// <summary>Read-only access to their own schedule and hours.</summary>
    public const string Staff = "Staff";

    public static readonly string[] All = [Admin, Staff];
}

public static class Policies
{
    /// <summary>Applied to every write endpoint that changes employees or the roster.</summary>
    public const string AdminOnly = "AdminOnly";
}
