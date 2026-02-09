using AutoMapper;
using Marcel.Application.Common;
using Marcel.Application.DTOs.Employees;
using Marcel.Application.Interfaces;
using Marcel.Domain.Entities;
using Marcel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Marcel.Infrastructure.Services;

public class DepartmentService : IDepartmentService
{
    private readonly MarcelDbContext _dbContext;
    private readonly IMapper _mapper;

    public DepartmentService(MarcelDbContext dbContext, IMapper mapper)
    {
        _dbContext = dbContext;
        _mapper = mapper;
    }

    public async Task<IReadOnlyCollection<DepartmentDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var departments = await _dbContext.Departments
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IReadOnlyCollection<DepartmentDto>>(departments);
    }

    public async Task<DepartmentDto> CreateAsync(CreateOrUpdateDepartmentDto request, CancellationToken cancellationToken = default)
    {
        if (await _dbContext.Departments.AnyAsync(x => x.Code == request.Code, cancellationToken))
        {
            throw new AppException("Department code already exists.");
        }

        var department = new Department
        {
            Name = request.Name,
            Code = request.Code,
            IsActive = request.IsActive
        };

        _dbContext.Departments.Add(department);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return _mapper.Map<DepartmentDto>(department);
    }

    public async Task<DepartmentDto> UpdateAsync(Guid id, CreateOrUpdateDepartmentDto request, CancellationToken cancellationToken = default)
    {
        var department = await _dbContext.Departments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new AppException("Department not found.", 404);

        if (await _dbContext.Departments.AnyAsync(x => x.Id != id && x.Code == request.Code, cancellationToken))
        {
            throw new AppException("Department code already exists.");
        }

        department.Name = request.Name;
        department.Code = request.Code;
        department.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return _mapper.Map<DepartmentDto>(department);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var department = await _dbContext.Departments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new AppException("Department not found.", 404);

        var hasEmployees = await _dbContext.Employees.AnyAsync(x => x.DepartmentId == id, cancellationToken);
        if (hasEmployees)
        {
            throw new AppException("Cannot delete department that still has employees.");
        }

        _dbContext.Departments.Remove(department);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
