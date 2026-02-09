using Marcel.Domain.Enums;

namespace Marcel.Domain.Entities;

public class LeaveRequest : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public Guid LeaveTypeId { get; set; }

    public DateOnly DateFrom { get; set; }
    public DateOnly DateTo { get; set; }
    public bool IsHalfDay { get; set; }
    public HalfDayPeriod? HalfDayPeriod { get; set; }

    public decimal RequestedDays { get; set; }
    public string Reason { get; set; } = string.Empty;

    public LeaveStatus Status { get; set; } = LeaveStatus.Pending;
    public int CurrentStep { get; set; } = 1;

    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? FinalizedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }

    public Employee? Employee { get; set; }
    public LeaveType? LeaveType { get; set; }
    public ICollection<LeaveApproval> Approvals { get; set; } = [];
}
