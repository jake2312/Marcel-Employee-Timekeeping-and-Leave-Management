using Marcel.Application.Common;
using Marcel.Application.DTOs.Reports;
using Marcel.Application.Interfaces;
using Marcel.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marcel.Api.Controllers;

[Authorize(Roles = $"{RoleConstants.Supervisor},{RoleConstants.Hr},{RoleConstants.Admin}")]
public class ReportsController : BaseApiController
{
    private readonly IReportsService _reportsService;

    public ReportsController(IReportsService reportsService)
    {
        _reportsService = reportsService;
    }

    [HttpGet("attendance")]
    public async Task<IActionResult> Attendance(
        [FromQuery] Guid? departmentId,
        [FromQuery] Guid? employeeId,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? export = null,
        CancellationToken cancellationToken = default)
    {
        var filter = new AttendanceReportFilterDto
        {
            DepartmentId = departmentId,
            EmployeeId = employeeId,
            From = from ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30)),
            To = to ?? DateOnly.FromDateTime(DateTime.UtcNow),
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        var (rows, totalCount) = await _reportsService.GetAttendanceReportAsync(filter, cancellationToken);

        if (string.Equals(export, "csv", StringComparison.OrdinalIgnoreCase))
        {
            var csv = await _reportsService.BuildAttendanceCsvAsync(rows, cancellationToken);
            var fileName = $"attendance-report-{DateTime.UtcNow:yyyyMMddHHmmss}.csv";
            return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", fileName);
        }

        var payload = new
        {
            items = rows,
            pageNumber,
            pageSize,
            totalCount
        };

        return Ok(ApiResponse<object>.Ok(payload, "Attendance report generated."));
    }

    [HttpGet("lates-undertimes")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<LateUndertimeReportRowDto>>>> LatesUndertimes(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken cancellationToken)
    {
        var start = from ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30));
        var end = to ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var result = await _reportsService.GetLateUndertimeReportAsync(start, end, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<LateUndertimeReportRowDto>>.Ok(result, "Late and undertime report generated."));
    }
}
