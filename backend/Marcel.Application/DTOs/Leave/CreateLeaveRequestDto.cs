using Marcel.Domain.Enums;

namespace Marcel.Application.DTOs.Leave;

public class CreateLeaveRequestDto
{
    public Guid LeaveTypeId { get; set; }
    public DateOnly DateFrom { get; set; }
    public DateOnly DateTo { get; set; }
    public bool IsHalfDay { get; set; }
    public HalfDayPeriod? HalfDayPeriod { get; set; }
    public string Reason { get; set; } = string.Empty;
}
