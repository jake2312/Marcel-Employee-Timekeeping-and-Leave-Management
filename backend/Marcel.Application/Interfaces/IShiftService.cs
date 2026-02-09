using Marcel.Application.DTOs.Employees;

namespace Marcel.Application.Interfaces;

public interface IShiftService
{
    Task<IReadOnlyCollection<ShiftDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ShiftDto> CreateAsync(CreateOrUpdateShiftDto request, CancellationToken cancellationToken = default);
    Task<ShiftDto> UpdateAsync(Guid id, CreateOrUpdateShiftDto request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
