using Marcel.Application.Common;
using Marcel.Application.DTOs.Employees;

namespace Marcel.Application.Interfaces;

public interface IEmployeeService
{
    Task<EmployeeDto> CreateAsync(CreateEmployeeDto request, CancellationToken cancellationToken = default);
    Task<EmployeeDto> UpdateAsync(Guid id, UpdateEmployeeDto request, CancellationToken cancellationToken = default);
    Task<EmployeeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResult<EmployeeDto>> GetPagedAsync(int pageNumber, int pageSize, Guid? departmentId, string? search, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
