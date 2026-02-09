namespace Marcel.Application.DTOs.Reports;

public class AttendanceReportFilterDto
{
    public Guid? DepartmentId { get; set; }
    public Guid? EmployeeId { get; set; }
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
