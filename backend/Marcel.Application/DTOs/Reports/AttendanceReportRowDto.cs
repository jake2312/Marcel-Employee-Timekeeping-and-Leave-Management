namespace Marcel.Application.DTOs.Reports;

public class AttendanceReportRowDto
{
    public Guid EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public DateOnly WorkDate { get; set; }
    public int TotalWorkedMinutes { get; set; }
    public int LateMinutes { get; set; }
    public int UndertimeMinutes { get; set; }
    public int OvertimeMinutes { get; set; }
    public string Status { get; set; } = string.Empty;
}
