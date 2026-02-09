namespace Marcel.Application.DTOs.Employees;

public class LeaveTypeDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public decimal DefaultAllocationDays { get; set; }
    public bool IsActive { get; set; }
}
