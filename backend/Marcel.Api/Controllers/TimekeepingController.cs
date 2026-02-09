using Marcel.Application.Common;
using Marcel.Application.DTOs.Timekeeping;
using Marcel.Application.Interfaces;
using Marcel.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marcel.Api.Controllers;

[Authorize(Roles = $"{RoleConstants.Employee},{RoleConstants.Supervisor},{RoleConstants.Hr},{RoleConstants.Admin}")]
public class TimekeepingController : BaseApiController
{
    private readonly ITimekeepingService _timekeepingService;

    public TimekeepingController(ITimekeepingService timekeepingService)
    {
        _timekeepingService = timekeepingService;
    }

    [HttpPost("clock-in")]
    public async Task<ActionResult<ApiResponse<AttendanceSessionDto>>> ClockIn([FromBody] ClockInRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _timekeepingService.ClockInAsync(GetCurrentUserId(), request, cancellationToken);
        return Ok(ApiResponse<AttendanceSessionDto>.Ok(result, "Clock-in successful."));
    }

    [HttpPost("clock-out")]
    public async Task<ActionResult<ApiResponse<AttendanceSessionDto>>> ClockOut([FromBody] ClockOutRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _timekeepingService.ClockOutAsync(GetCurrentUserId(), request, cancellationToken);
        return Ok(ApiResponse<AttendanceSessionDto>.Ok(result, "Clock-out successful."));
    }

    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<AttendanceSessionDto>>>> GetMe(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken cancellationToken)
    {
        var start = from ?? DateTime.UtcNow.AddDays(-14);
        var end = to ?? DateTime.UtcNow;

        var result = await _timekeepingService.GetMySessionsAsync(GetCurrentUserId(), start, end, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<AttendanceSessionDto>>.Ok(result, "Attendance sessions retrieved."));
    }

    [Authorize(Roles = $"{RoleConstants.Supervisor},{RoleConstants.Hr},{RoleConstants.Admin}")]
    [HttpGet("employee/{id:guid}")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<AttendanceSessionDto>>>> GetEmployee(
        Guid id,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken cancellationToken)
    {
        var start = from ?? DateTime.UtcNow.AddDays(-14);
        var end = to ?? DateTime.UtcNow;

        var result = await _timekeepingService.GetEmployeeSessionsAsync(id, start, end, cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<AttendanceSessionDto>>.Ok(result, "Employee attendance sessions retrieved."));
    }

    [Authorize(Roles = $"{RoleConstants.Hr},{RoleConstants.Admin}")]
    [HttpPost("admin/close-open-session")]
    public async Task<ActionResult<ApiResponse<AttendanceSessionDto>>> CloseOpenSession([FromBody] CloseOpenSessionRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _timekeepingService.CloseOpenSessionAsync(GetCurrentUserId(), request, cancellationToken);
        return Ok(ApiResponse<AttendanceSessionDto>.Ok(result, "Open session closed successfully."));
    }
}
