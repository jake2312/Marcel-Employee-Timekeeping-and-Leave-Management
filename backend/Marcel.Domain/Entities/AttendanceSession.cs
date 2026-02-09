using Marcel.Domain.Enums;

namespace Marcel.Domain.Entities;

public class AttendanceSession : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public DateOnly WorkDate { get; set; }

    public DateTime ClockInUtc { get; set; }
    public DateTime? ClockOutUtc { get; set; }

    public string Method { get; set; } = "web";
    public string? ClockInDeviceInfo { get; set; }
    public string? ClockOutDeviceInfo { get; set; }
    public string? Notes { get; set; }

    public AttendanceSessionStatus Status { get; set; } = AttendanceSessionStatus.Open;
    public bool IsManuallyClosed { get; set; }
    public Guid? ClosedByEmployeeId { get; set; }
    public string? ClosedReason { get; set; }

    public Employee? Employee { get; set; }
    public ICollection<AttendanceLog> Logs { get; set; } = [];
}
