using Marcel.Domain.Enums;

namespace Marcel.Application.DTOs.Leave;

public class LeaveRequestDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public Guid LeaveTypeId { get; set; }
    public string LeaveTypeName { get; set; } = string.Empty;

    public DateOnly DateFrom { get; set; }
    public DateOnly DateTo { get; set; }
    public bool IsHalfDay { get; set; }
    public decimal RequestedDays { get; set; }
    public string Reason { get; set; } = string.Empty;

    public LeaveStatus Status { get; set; }
    public int CurrentStep { get; set; }
    public DateTime SubmittedAtUtc { get; set; }
    public DateTime? FinalizedAtUtc { get; set; }
}
