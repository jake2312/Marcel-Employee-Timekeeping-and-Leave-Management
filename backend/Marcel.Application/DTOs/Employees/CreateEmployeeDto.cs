using Marcel.Domain.Enums;

namespace Marcel.Application.DTOs.Employees;

public class CreateEmployeeDto
{
    public string EmployeeCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    public Guid DepartmentId { get; set; }
    public Guid? SupervisorId { get; set; }
    public Guid? ShiftId { get; set; }

    public EmploymentStatus EmploymentStatus { get; set; } = EmploymentStatus.Active;
    public IReadOnlyCollection<string> Roles { get; set; } = [];
}
