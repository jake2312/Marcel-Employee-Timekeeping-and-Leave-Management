namespace Marcel.Application.DTOs.Timekeeping;

public class CloseOpenSessionRequestDto
{
    public Guid EmployeeId { get; set; }
    public DateTime? ClockOutUtc { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Notes { get; set; }
}
