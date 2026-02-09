using Marcel.Application.DTOs.Employees;

namespace Marcel.Application.Interfaces;

public interface IDepartmentService
{
    Task<IReadOnlyCollection<DepartmentDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<DepartmentDto> CreateAsync(CreateOrUpdateDepartmentDto request, CancellationToken cancellationToken = default);
    Task<DepartmentDto> UpdateAsync(Guid id, CreateOrUpdateDepartmentDto request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
