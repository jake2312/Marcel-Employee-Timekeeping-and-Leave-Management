using Marcel.Domain.Enums;

namespace Marcel.Application.DTOs.Auth;

public class UserProfileDto
{
    public Guid UserId { get; set; }
    public Guid? EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public Guid? SupervisorId { get; set; }
    public EmploymentStatus EmploymentStatus { get; set; }
    public IReadOnlyCollection<string> Roles { get; set; } = [];
}
