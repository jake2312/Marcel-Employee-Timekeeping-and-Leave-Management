using AutoMapper;
using Marcel.Application.Common;
using Marcel.Application.DTOs.Employees;
using Marcel.Application.Interfaces;
using Marcel.Domain.Entities;
using Marcel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Marcel.Infrastructure.Services;

public class ShiftService : IShiftService
{
    private readonly MarcelDbContext _dbContext;
    private readonly IMapper _mapper;

    public ShiftService(MarcelDbContext dbContext, IMapper mapper)
    {
        _dbContext = dbContext;
        _mapper = mapper;
    }

    public async Task<IReadOnlyCollection<ShiftDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var shifts = await _dbContext.Shifts.AsNoTracking().OrderBy(x => x.Name).ToListAsync(cancellationToken);
        return _mapper.Map<IReadOnlyCollection<ShiftDto>>(shifts);
    }

    public async Task<ShiftDto> CreateAsync(CreateOrUpdateShiftDto request, CancellationToken cancellationToken = default)
    {
        if (await _dbContext.Shifts.AnyAsync(x => x.Name == request.Name, cancellationToken))
        {
            throw new AppException("Shift name already exists.");
        }

        var shift = new Shift
        {
            Name = request.Name,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            GracePeriodMinutes = request.GracePeriodMinutes,
            RequiredMinutes = request.RequiredMinutes,
            IsActive = request.IsActive
        };

        _dbContext.Shifts.Add(shift);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return _mapper.Map<ShiftDto>(shift);
    }

    public async Task<ShiftDto> UpdateAsync(Guid id, CreateOrUpdateShiftDto request, CancellationToken cancellationToken = default)
    {
        var shift = await _dbContext.Shifts.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new AppException("Shift not found.", 404);

        if (await _dbContext.Shifts.AnyAsync(x => x.Id != id && x.Name == request.Name, cancellationToken))
        {
            throw new AppException("Shift name already exists.");
        }

        shift.Name = request.Name;
        shift.StartTime = request.StartTime;
        shift.EndTime = request.EndTime;
        shift.GracePeriodMinutes = request.GracePeriodMinutes;
        shift.RequiredMinutes = request.RequiredMinutes;
        shift.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return _mapper.Map<ShiftDto>(shift);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var shift = await _dbContext.Shifts.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new AppException("Shift not found.", 404);

        var hasEmployees = await _dbContext.Employees.AnyAsync(x => x.ShiftId == id, cancellationToken);
        if (hasEmployees)
        {
            throw new AppException("Cannot delete a shift that is assigned to employees.");
        }

        _dbContext.Shifts.Remove(shift);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
