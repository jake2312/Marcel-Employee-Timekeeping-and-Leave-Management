namespace Marcel.Domain.Constants;

public static class RoleConstants
{
    public const string Admin = "Admin";
    public const string Hr = "HR";
    public const string Supervisor = "Supervisor";
    public const string Employee = "Employee";

    public static readonly string[] All = [Admin, Hr, Supervisor, Employee];
}
