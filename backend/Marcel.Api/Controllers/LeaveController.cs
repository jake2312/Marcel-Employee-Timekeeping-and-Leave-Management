using Marcel.Application.Common;
using Marcel.Application.DTOs.Leave;
using Marcel.Application.Interfaces;
using Marcel.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marcel.Api.Controllers;

[Authorize]
public class LeaveController : BaseApiController
{
    private readonly ILeaveService _leaveService;

    public LeaveController(ILeaveService leaveService)
    {
        _leaveService = leaveService;
    }

    [Authorize(Roles = $"{RoleConstants.Employee},{RoleConstants.Supervisor},{RoleConstants.Hr},{RoleConstants.Admin}")]
    [HttpPost("request")]
    public async Task<ActionResult<ApiResponse<LeaveRequestDto>>> RequestLeave([FromBody] CreateLeaveRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _leaveService.CreateRequestAsync(GetCurrentUserId(), request, cancellationToken);
        return Ok(ApiResponse<LeaveRequestDto>.Ok(result, "Leave request submitted."));
    }

    [Authorize(Roles = $"{RoleConstants.Employee},{RoleConstants.Supervisor},{RoleConstants.Hr},{RoleConstants.Admin}")]
    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<LeaveRequestDto>>>> GetMyRequests(CancellationToken cancellationToken)
    {
        var result = await _leaveService.GetMyRequestsAsync(GetCurrentUserId(), cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<LeaveRequestDto>>.Ok(result, "Leave requests retrieved."));
    }

    [Authorize(Roles = $"{RoleConstants.Employee},{RoleConstants.Supervisor},{RoleConstants.Hr},{RoleConstants.Admin}")]
    [HttpGet("balances/me")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<LeaveBalanceDto>>>> GetMyBalances(CancellationToken cancellationToken)
    {
        var result = await _leaveService.GetMyBalancesAsync(GetCurrentUserId(), cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<LeaveBalanceDto>>.Ok(result, "Leave balances retrieved."));
    }

    [Authorize(Roles = $"{RoleConstants.Supervisor},{RoleConstants.Hr},{RoleConstants.Admin}")]
    [HttpGet("pending")]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<LeaveRequestDto>>>> GetPending(CancellationToken cancellationToken)
    {
        var result = await _leaveService.GetPendingRequestsAsync(GetCurrentUserId(), cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<LeaveRequestDto>>.Ok(result, "Pending leave requests retrieved."));
    }

    [Authorize(Roles = $"{RoleConstants.Supervisor},{RoleConstants.Hr},{RoleConstants.Admin}")]
    [HttpPost("{id:guid}/approve")]
    public async Task<ActionResult<ApiResponse<LeaveRequestDto>>> Approve(Guid id, [FromBody] LeaveDecisionDto request, CancellationToken cancellationToken)
    {
        var result = await _leaveService.ApproveAsync(GetCurrentUserId(), id, request, cancellationToken);
        return Ok(ApiResponse<LeaveRequestDto>.Ok(result, "Leave request approved."));
    }

    [Authorize(Roles = $"{RoleConstants.Supervisor},{RoleConstants.Hr},{RoleConstants.Admin}")]
    [HttpPost("{id:guid}/deny")]
    public async Task<ActionResult<ApiResponse<LeaveRequestDto>>> Deny(Guid id, [FromBody] LeaveDecisionDto request, CancellationToken cancellationToken)
    {
        var result = await _leaveService.DenyAsync(GetCurrentUserId(), id, request, cancellationToken);
        return Ok(ApiResponse<LeaveRequestDto>.Ok(result, "Leave request denied."));
    }

    [Authorize(Roles = $"{RoleConstants.Employee},{RoleConstants.Supervisor},{RoleConstants.Hr},{RoleConstants.Admin}")]
    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<ApiResponse<LeaveRequestDto>>> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var result = await _leaveService.CancelAsync(GetCurrentUserId(), id, cancellationToken);
        return Ok(ApiResponse<LeaveRequestDto>.Ok(result, "Leave request cancelled."));
    }
}
