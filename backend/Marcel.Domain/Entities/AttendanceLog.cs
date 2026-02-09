using Marcel.Domain.Enums;

namespace Marcel.Domain.Entities;

public class AttendanceLog : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public Guid? SessionId { get; set; }

    public AttendanceEventType EventType { get; set; }
    public DateTime TimestampUtc { get; set; }

    public string Method { get; set; } = "web";
    public string? DeviceInfo { get; set; }
    public string? Notes { get; set; }

    public Employee? Employee { get; set; }
    public AttendanceSession? Session { get; set; }
}
