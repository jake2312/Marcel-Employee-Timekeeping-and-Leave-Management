using Marcel.Application.Common;
using Marcel.Application.DTOs.Employees;
using Marcel.Application.Interfaces;
using Marcel.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marcel.Api.Controllers;

[Authorize(Roles = $"{RoleConstants.Admin},{RoleConstants.Hr}")]
public class ShiftsController : BaseApiController
{
    private readonly IShiftService _shiftService;

    public ShiftsController(IShiftService shiftService)
    {
        _shiftService = shiftService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<ShiftDto>>>> Get(CancellationToken cancellationToken)
    {
        var result = await _shiftService.GetAllAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<ShiftDto>>.Ok(result, "Shifts retrieved."));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<ShiftDto>>> Create([FromBody] CreateOrUpdateShiftDto request, CancellationToken cancellationToken)
    {
        var result = await _shiftService.CreateAsync(request, cancellationToken);
        return Ok(ApiResponse<ShiftDto>.Ok(result, "Shift created."));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<ShiftDto>>> Update(Guid id, [FromBody] CreateOrUpdateShiftDto request, CancellationToken cancellationToken)
    {
        var result = await _shiftService.UpdateAsync(id, request, cancellationToken);
        return Ok(ApiResponse<ShiftDto>.Ok(result, "Shift updated."));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _shiftService.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Shift deleted."));
    }
}
