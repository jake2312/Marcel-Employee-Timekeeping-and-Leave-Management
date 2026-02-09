using Marcel.Domain.Enums;

namespace Marcel.Application.DTOs.Timekeeping;

public class AttendanceDailySummaryDto
{
    public Guid EmployeeId { get; set; }
    public DateOnly WorkDate { get; set; }
    public int TotalWorkedMinutes { get; set; }
    public int BreakMinutes { get; set; }
    public int LateMinutes { get; set; }
    public int UndertimeMinutes { get; set; }
    public int OvertimeMinutes { get; set; }
    public AttendanceDayStatus Status { get; set; }
}
