namespace Marcel.Application.DTOs.Reports;

public class LateUndertimeReportRowDto
{
    public Guid EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public int TotalLateMinutes { get; set; }
    public int TotalUndertimeMinutes { get; set; }
    public int IncompleteDays { get; set; }
}
