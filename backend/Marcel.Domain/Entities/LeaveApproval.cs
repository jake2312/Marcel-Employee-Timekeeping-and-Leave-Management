using Marcel.Domain.Enums;

namespace Marcel.Domain.Entities;

public class LeaveApproval : BaseEntity
{
    public Guid LeaveRequestId { get; set; }
    public int Step { get; set; }

    public Guid ApproverEmployeeId { get; set; }
    public ApprovalDecision Decision { get; set; }
    public string? Comments { get; set; }
    public DateTime ActionAtUtc { get; set; } = DateTime.UtcNow;

    public LeaveRequest? LeaveRequest { get; set; }
    public Employee? ApproverEmployee { get; set; }
}
