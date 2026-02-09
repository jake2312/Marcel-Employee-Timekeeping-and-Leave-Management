using AutoMapper;
using Marcel.Application.Common;
using Marcel.Application.DTOs.Employees;
using Marcel.Application.Interfaces;
using Marcel.Domain.Entities;
using Marcel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Marcel.Infrastructure.Services;

public class LeaveTypeService : ILeaveTypeService
{
    private readonly MarcelDbContext _dbContext;
    private readonly IMapper _mapper;

    public LeaveTypeService(MarcelDbContext dbContext, IMapper mapper)
    {
        _dbContext = dbContext;
        _mapper = mapper;
    }

    public async Task<IReadOnlyCollection<LeaveTypeDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var leaveTypes = await _dbContext.LeaveTypes
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IReadOnlyCollection<LeaveTypeDto>>(leaveTypes);
    }

    public async Task<LeaveTypeDto> CreateAsync(CreateOrUpdateLeaveTypeDto request, CancellationToken cancellationToken = default)
    {
        if (await _dbContext.LeaveTypes.AnyAsync(x => x.Code == request.Code, cancellationToken))
        {
            throw new AppException("Leave type code already exists.");
        }

        var leaveType = new LeaveType
        {
            Name = request.Name,
            Code = request.Code,
            DefaultAllocationDays = request.DefaultAllocationDays,
            IsActive = request.IsActive
        };

        _dbContext.LeaveTypes.Add(leaveType);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return _mapper.Map<LeaveTypeDto>(leaveType);
    }

    public async Task<LeaveTypeDto> UpdateAsync(Guid id, CreateOrUpdateLeaveTypeDto request, CancellationToken cancellationToken = default)
    {
        var leaveType = await _dbContext.LeaveTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new AppException("Leave type not found.", 404);

        if (await _dbContext.LeaveTypes.AnyAsync(x => x.Id != id && x.Code == request.Code, cancellationToken))
        {
            throw new AppException("Leave type code already exists.");
        }

        leaveType.Name = request.Name;
        leaveType.Code = request.Code;
        leaveType.DefaultAllocationDays = request.DefaultAllocationDays;
        leaveType.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return _mapper.Map<LeaveTypeDto>(leaveType);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var leaveType = await _dbContext.LeaveTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new AppException("Leave type not found.", 404);

        var hasUsage = await _dbContext.LeaveRequests.AnyAsync(x => x.LeaveTypeId == id, cancellationToken);
        if (hasUsage)
        {
            leaveType.IsActive = false;
        }
        else
        {
            _dbContext.LeaveTypes.Remove(leaveType);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
