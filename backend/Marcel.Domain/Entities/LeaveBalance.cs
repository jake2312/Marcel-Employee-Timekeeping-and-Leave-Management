namespace Marcel.Domain.Entities;

public class LeaveBalance : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public Guid LeaveTypeId { get; set; }
    public int Year { get; set; }

    public decimal AllocatedDays { get; set; }
    public decimal CarriedForwardDays { get; set; }
    public decimal UsedDays { get; set; }

    public decimal RemainingDays => (AllocatedDays + CarriedForwardDays) - UsedDays;

    public Employee? Employee { get; set; }
    public LeaveType? LeaveType { get; set; }
}
