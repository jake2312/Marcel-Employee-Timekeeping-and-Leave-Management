using Marcel.Domain.Enums;

namespace Marcel.Application.DTOs.Timekeeping;

public class ClockInRequestDto
{
    public string Method { get; set; } = "web";
    public string? DeviceInfo { get; set; }
    public string? Notes { get; set; }
}
