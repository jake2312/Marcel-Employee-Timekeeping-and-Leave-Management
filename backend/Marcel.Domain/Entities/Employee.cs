using Marcel.Domain.Enums;

namespace Marcel.Domain.Entities;

public class Employee : BaseEntity
{
    public Guid UserId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public Guid DepartmentId { get; set; }
    public Guid? SupervisorId { get; set; }
    public Guid? ShiftId { get; set; }

    public EmploymentStatus EmploymentStatus { get; set; } = EmploymentStatus.Active;
    public DateTime DateHiredUtc { get; set; } = DateTime.UtcNow;

    public Department? Department { get; set; }
    public Employee? Supervisor { get; set; }
    public Shift? Shift { get; set; }

    public ICollection<Employee> TeamMembers { get; set; } = [];
    public ICollection<AttendanceSession> AttendanceSessions { get; set; } = [];
    public ICollection<AttendanceLog> AttendanceLogs { get; set; } = [];
    public ICollection<AttendanceDailySummary> AttendanceDailySummaries { get; set; } = [];
    public ICollection<LeaveRequest> LeaveRequests { get; set; } = [];
    public ICollection<LeaveBalance> LeaveBalances { get; set; } = [];

    public string FullName => $"{FirstName} {LastName}".Trim();
}
