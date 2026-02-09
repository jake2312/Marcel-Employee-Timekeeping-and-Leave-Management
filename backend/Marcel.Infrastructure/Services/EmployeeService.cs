using Marcel.Application.Common;
using Marcel.Application.DTOs.Employees;
using Marcel.Application.Interfaces;
using Marcel.Domain.Constants;
using Marcel.Domain.Entities;
using Marcel.Infrastructure.Identity;
using Marcel.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Marcel.Infrastructure.Services;

public class EmployeeService : IEmployeeService
{
    private readonly MarcelDbContext _dbContext;
    private readonly UserManager<AppUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly IAuditService _auditService;

    public EmployeeService(
        MarcelDbContext dbContext,
        UserManager<AppUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        IAuditService auditService)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _roleManager = roleManager;
        _auditService = auditService;
    }

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeDto request, CancellationToken cancellationToken = default)
    {
        await EnsureRelationsExistAsync(request.DepartmentId, request.SupervisorId, request.ShiftId, cancellationToken);

        var existingCode = await _dbContext.Employees.AnyAsync(x => x.EmployeeCode == request.EmployeeCode, cancellationToken);
        if (existingCode)
        {
            throw new AppException("Employee code already exists.");
        }

        var user = new AppUser
        {
            UserName = request.Email,
            Email = request.Email,
            EmailConfirmed = true
        };

        var createUserResult = await _userManager.CreateAsync(user, request.Password);
        if (!createUserResult.Succeeded)
        {
            throw new AppException("Unable to create user.", 400, createUserResult.Errors.Select(x => x.Description).ToList());
        }

        var roles = request.Roles.Any() ? request.Roles.Distinct(StringComparer.OrdinalIgnoreCase).ToArray() : [RoleConstants.Employee];
        await EnsureRolesExistAsync(roles);
        await _userManager.AddToRolesAsync(user, roles);

        var employee = new Employee
        {
            UserId = user.Id,
            EmployeeCode = request.EmployeeCode,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            DepartmentId = request.DepartmentId,
            SupervisorId = request.SupervisorId,
            ShiftId = request.ShiftId,
            EmploymentStatus = request.EmploymentStatus,
            DateHiredUtc = DateTime.UtcNow
        };

        _dbContext.Employees.Add(employee);

        var leaveTypes = await _dbContext.LeaveTypes.Where(x => x.IsActive).ToListAsync(cancellationToken);
        var currentYear = DateTime.UtcNow.Year;

        foreach (var leaveType in leaveTypes)
        {
            _dbContext.LeaveBalances.Add(new LeaveBalance
            {
                Employee = employee,
                LeaveTypeId = leaveType.Id,
                Year = currentYear,
                AllocatedDays = leaveType.DefaultAllocationDays,
                CarriedForwardDays = 0,
                UsedDays = 0
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.WriteAsync(
            "EmployeeCreated",
            nameof(Employee),
            employee.Id.ToString(),
            null,
            new { employee.EmployeeCode, employee.Email, Roles = roles },
            cancellationToken: cancellationToken);

        return await BuildEmployeeDtoAsync(employee.Id, cancellationToken)
            ?? throw new AppException("Unable to map employee.", 500);
    }

    public async Task<EmployeeDto> UpdateAsync(Guid id, UpdateEmployeeDto request, CancellationToken cancellationToken = default)
    {
        var employee = await _dbContext.Employees.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new AppException("Employee not found.", 404);

        await EnsureRelationsExistAsync(request.DepartmentId, request.SupervisorId, request.ShiftId, cancellationToken);

        var duplicateCode = await _dbContext.Employees.AnyAsync(x => x.Id != id && x.EmployeeCode == request.EmployeeCode, cancellationToken);
        if (duplicateCode)
        {
            throw new AppException("Employee code already exists.");
        }

        var duplicateEmail = await _dbContext.Employees.AnyAsync(x => x.Id != id && x.Email == request.Email, cancellationToken);
        if (duplicateEmail)
        {
            throw new AppException("Email already exists.");
        }

        var beforeSnapshot = new
        {
            employee.EmployeeCode,
            employee.FirstName,
            employee.LastName,
            employee.Email,
            employee.DepartmentId,
            employee.SupervisorId,
            employee.ShiftId,
            employee.EmploymentStatus
        };

        employee.EmployeeCode = request.EmployeeCode;
        employee.FirstName = request.FirstName;
        employee.LastName = request.LastName;
        employee.Email = request.Email;
        employee.DepartmentId = request.DepartmentId;
        employee.SupervisorId = request.SupervisorId;
        employee.ShiftId = request.ShiftId;
        employee.EmploymentStatus = request.EmploymentStatus;

        var user = await _userManager.Users.FirstOrDefaultAsync(x => x.Id == employee.UserId, cancellationToken)
            ?? throw new AppException("Employee user account not found.", 404);

        user.Email = request.Email;
        user.UserName = request.Email;
        var userUpdateResult = await _userManager.UpdateAsync(user);
        if (!userUpdateResult.Succeeded)
        {
            throw new AppException("Unable to update employee user account.", 400, userUpdateResult.Errors.Select(x => x.Description).ToList());
        }

        var requestedRoles = request.Roles.Any() ? request.Roles.Distinct(StringComparer.OrdinalIgnoreCase).ToArray() : [RoleConstants.Employee];
        await EnsureRolesExistAsync(requestedRoles);

        var currentRoles = await _userManager.GetRolesAsync(user);
        var rolesToAdd = requestedRoles.Except(currentRoles, StringComparer.OrdinalIgnoreCase).ToArray();
        var rolesToRemove = currentRoles.Except(requestedRoles, StringComparer.OrdinalIgnoreCase).ToArray();

        if (rolesToAdd.Length != 0)
        {
            await _userManager.AddToRolesAsync(user, rolesToAdd);
        }

        if (rolesToRemove.Length != 0)
        {
            await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
            await _auditService.WriteAsync(
                "RoleChanged",
                nameof(Employee),
                employee.Id.ToString(),
                new { PreviousRoles = currentRoles },
                new { UpdatedRoles = requestedRoles },
                cancellationToken: cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.WriteAsync(
            "EmployeeUpdated",
            nameof(Employee),
            employee.Id.ToString(),
            beforeSnapshot,
            new
            {
                employee.EmployeeCode,
                employee.FirstName,
                employee.LastName,
                employee.Email,
                employee.DepartmentId,
                employee.SupervisorId,
                employee.ShiftId,
                employee.EmploymentStatus,
                Roles = requestedRoles
            },
            cancellationToken: cancellationToken);

        return await BuildEmployeeDtoAsync(id, cancellationToken)
            ?? throw new AppException("Unable to map employee.", 500);
    }

    public async Task<EmployeeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await BuildEmployeeDtoAsync(id, cancellationToken);

    public async Task<PagedResult<EmployeeDto>> GetPagedAsync(int pageNumber, int pageSize, Guid? departmentId, string? search, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Employees
            .Include(x => x.Department)
            .Include(x => x.Shift)
            .Include(x => x.Supervisor)
            .AsNoTracking()
            .AsQueryable();

        if (departmentId.HasValue)
        {
            query = query.Where(x => x.DepartmentId == departmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToLower();
            query = query.Where(x =>
                x.EmployeeCode.ToLower().Contains(normalized) ||
                x.FirstName.ToLower().Contains(normalized) ||
                x.LastName.ToLower().Contains(normalized) ||
                x.Email.ToLower().Contains(normalized));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var employees = await query
            .OrderBy(x => x.LastName)
            .ThenBy(x => x.FirstName)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = new List<EmployeeDto>(employees.Count);
        foreach (var employee in employees)
        {
            items.Add(await MapEmployeeAsync(employee, cancellationToken));
        }

        return new PagedResult<EmployeeDto>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var employee = await _dbContext.Employees.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new AppException("Employee not found.", 404);

        var beforeSnapshot = new { employee.EmploymentStatus };

        employee.EmploymentStatus = Domain.Enums.EmploymentStatus.Inactive;

        var user = await _userManager.Users.FirstOrDefaultAsync(x => x.Id == employee.UserId, cancellationToken);
        if (user is not null)
        {
            user.LockoutEnabled = true;
            user.LockoutEnd = DateTimeOffset.MaxValue;
            await _userManager.UpdateAsync(user);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.WriteAsync(
            "EmployeeDeleted",
            nameof(Employee),
            id.ToString(),
            beforeSnapshot,
            new { employee.EmploymentStatus },
            cancellationToken: cancellationToken);
    }

    private async Task EnsureRelationsExistAsync(Guid departmentId, Guid? supervisorId, Guid? shiftId, CancellationToken cancellationToken)
    {
        var departmentExists = await _dbContext.Departments.AnyAsync(x => x.Id == departmentId, cancellationToken);
        if (!departmentExists)
        {
            throw new AppException("Department not found.");
        }

        if (supervisorId.HasValue)
        {
            var supervisorExists = await _dbContext.Employees.AnyAsync(x => x.Id == supervisorId.Value, cancellationToken);
            if (!supervisorExists)
            {
                throw new AppException("Supervisor not found.");
            }
        }

        if (shiftId.HasValue)
        {
            var shiftExists = await _dbContext.Shifts.AnyAsync(x => x.Id == shiftId.Value, cancellationToken);
            if (!shiftExists)
            {
                throw new AppException("Shift not found.");
            }
        }
    }

    private async Task EnsureRolesExistAsync(IEnumerable<string> roles)
    {
        foreach (var role in roles)
        {
            if (!await _roleManager.RoleExistsAsync(role))
            {
                throw new AppException($"Role '{role}' does not exist.");
            }
        }
    }

    private async Task<EmployeeDto?> BuildEmployeeDtoAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var employee = await _dbContext.Employees
            .Include(x => x.Department)
            .Include(x => x.Shift)
            .Include(x => x.Supervisor)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == employeeId, cancellationToken);

        return employee is null ? null : await MapEmployeeAsync(employee, cancellationToken);
    }

    private async Task<EmployeeDto> MapEmployeeAsync(Employee employee, CancellationToken cancellationToken)
    {
        var user = await _userManager.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == employee.UserId, cancellationToken);
        var roles = user is null ? Array.Empty<string>() : (await _userManager.GetRolesAsync(user)).ToArray();

        return new EmployeeDto
        {
            Id = employee.Id,
            EmployeeCode = employee.EmployeeCode,
            FirstName = employee.FirstName,
            LastName = employee.LastName,
            Email = employee.Email,
            DepartmentId = employee.DepartmentId,
            DepartmentName = employee.Department?.Name ?? string.Empty,
            SupervisorId = employee.SupervisorId,
            SupervisorName = employee.Supervisor?.FullName ?? string.Empty,
            ShiftId = employee.ShiftId,
            ShiftName = employee.Shift?.Name ?? string.Empty,
            EmploymentStatus = employee.EmploymentStatus,
            Roles = roles
        };
    }
}
