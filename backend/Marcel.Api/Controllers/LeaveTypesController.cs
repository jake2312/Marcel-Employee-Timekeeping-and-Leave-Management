using Marcel.Application.Common;
using Marcel.Application.DTOs.Employees;
using Marcel.Application.Interfaces;
using Marcel.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marcel.Api.Controllers;

[Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.Hr}")]
[Route("api/leave-types")]
public class LeaveTypesController : BaseApiController
{
    private readonly ILeaveTypeService _leaveTypeService;

    public LeaveTypesController(ILeaveTypeService leaveTypeService)
    {
        _leaveTypeService = leaveTypeService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<LeaveTypeDto>>>> Get(CancellationToken cancellationToken)
    {
        var result = await _leaveTypeService.GetAllAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<LeaveTypeDto>>.Ok(result, "Leave types retrieved."));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<LeaveTypeDto>>> Create([FromBody] CreateOrUpdateLeaveTypeDto request, CancellationToken cancellationToken)
    {
        var result = await _leaveTypeService.CreateAsync(request, cancellationToken);
        return Ok(ApiResponse<LeaveTypeDto>.Ok(result, "Leave type created."));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<LeaveTypeDto>>> Update(Guid id, [FromBody] CreateOrUpdateLeaveTypeDto request, CancellationToken cancellationToken)
    {
        var result = await _leaveTypeService.UpdateAsync(id, request, cancellationToken);
        return Ok(ApiResponse<LeaveTypeDto>.Ok(result, "Leave type updated."));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _leaveTypeService.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Leave type updated/deleted."));
    }
}
