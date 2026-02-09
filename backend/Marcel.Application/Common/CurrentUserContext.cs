namespace Marcel.Application.Common;

public class CurrentUserContext
{
    public Guid UserId { get; init; }
    public Guid? EmployeeId { get; init; }
    public string Email { get; init; } = string.Empty;
    public IReadOnlyCollection<string> Roles { get; init; } = [];

    public bool IsInRole(string role) => Roles.Contains(role, StringComparer.OrdinalIgnoreCase);
}
