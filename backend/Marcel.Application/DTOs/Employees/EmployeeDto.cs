using Marcel.Domain.Enums;

namespace Marcel.Application.DTOs.Employees;

public class EmployeeDto
{
    public Guid Id { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;

    public Guid? SupervisorId { get; set; }
    public string SupervisorName { get; set; } = string.Empty;

    public Guid? ShiftId { get; set; }
    public string ShiftName { get; set; } = string.Empty;

    public EmploymentStatus EmploymentStatus { get; set; }
    public IReadOnlyCollection<string> Roles { get; set; } = [];
}
