namespace Marcel.Application.DTOs.Timekeeping;

public class ClockOutRequestDto
{
    public string Method { get; set; } = "web";
    public string? DeviceInfo { get; set; }
    public string? Notes { get; set; }
}
