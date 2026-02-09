using Marcel.Domain.Enums;

namespace Marcel.Application.DTOs.Timekeeping;

public class AttendanceSessionDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public DateOnly WorkDate { get; set; }
    public DateTime ClockInUtc { get; set; }
    public DateTime? ClockOutUtc { get; set; }
    public AttendanceSessionStatus Status { get; set; }
    public bool IsManuallyClosed { get; set; }
    public string? ClosedReason { get; set; }
    public string Method { get; set; } = string.Empty;
    public string? Notes { get; set; }
}
