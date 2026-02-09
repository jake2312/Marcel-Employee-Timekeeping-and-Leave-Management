using Marcel.Application.DTOs.Employees;

namespace Marcel.Application.Interfaces;

public interface ILeaveTypeService
{
    Task<IReadOnlyCollection<LeaveTypeDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<LeaveTypeDto> CreateAsync(CreateOrUpdateLeaveTypeDto request, CancellationToken cancellationToken = default);
    Task<LeaveTypeDto> UpdateAsync(Guid id, CreateOrUpdateLeaveTypeDto request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
