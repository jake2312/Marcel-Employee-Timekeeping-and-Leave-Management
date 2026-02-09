namespace Marcel.Application.DTOs.Employees;

public class CreateOrUpdateShiftDto
{
    public string Name { get; set; } = string.Empty;
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int GracePeriodMinutes { get; set; }
    public int RequiredMinutes { get; set; }
    public bool IsActive { get; set; } = true;
}
