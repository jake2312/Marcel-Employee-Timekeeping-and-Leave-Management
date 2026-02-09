using AutoMapper;
using Marcel.Application.Common;
using Marcel.Application.DTOs.Leave;
using Marcel.Application.Interfaces;
using Marcel.Application.Rules;
using Marcel.Domain.Constants;
using Marcel.Domain.Entities;
using Marcel.Domain.Enums;
using Marcel.Infrastructure.Identity;
using Marcel.Infrastructure.Options;
using Marcel.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Marcel.Infrastructure.Services;

public class LeaveService : ILeaveService
{
    private readonly MarcelDbContext _dbContext;
    private readonly UserManager<AppUser> _userManager;
    private readonly IMapper _mapper;
    private readonly IAuditService _auditService;
    private readonly LeaveWorkflowOptions _workflowOptions;

    public LeaveService(
        MarcelDbContext dbContext,
        UserManager<AppUser> userManager,
        IMapper mapper,
        IAuditService auditService,
        IOptions<LeaveWorkflowOptions> workflowOptions)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _mapper = mapper;
        _auditService = auditService;
        _workflowOptions = workflowOptions.Value;
    }

    public async Task<LeaveRequestDto> CreateRequestAsync(Guid userId, CreateLeaveRequestDto request, CancellationToken cancellationToken = default)
    {
        var employee = await _dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken)
            ?? throw new AppException("Employee profile not found.", 404);

        var leaveType = await _dbContext.LeaveTypes.FirstOrDefaultAsync(x => x.Id == request.LeaveTypeId && x.IsActive, cancellationToken)
            ?? throw new AppException("Leave type not found or inactive.", 404);

        var hasOverlap = await _dbContext.LeaveRequests.AnyAsync(x =>
            x.EmployeeId == employee.Id &&
            (x.Status == LeaveStatus.Pending || x.Status == LeaveStatus.Approved) &&
            LeaveRules.Overlaps(x.DateFrom, x.DateTo, request.DateFrom, request.DateTo),
            cancellationToken);

        if (hasOverlap)
        {
            throw new AppException("Leave request conflicts with an existing leave record.");
        }

        var requestedDays = LeaveRules.ComputeRequestedDays(request.DateFrom, request.DateTo, request.IsHalfDay);
        var year = request.DateFrom.Year;

        var balance = await GetOrCreateBalanceAsync(employee.Id, leaveType, year, cancellationToken);
        if (balance.RemainingDays < requestedDays)
        {
            throw new AppException("Insufficient leave balance for this request.");
        }

        var leaveRequest = new LeaveRequest
        {
            EmployeeId = employee.Id,
            LeaveTypeId = request.LeaveTypeId,
            DateFrom = request.DateFrom,
            DateTo = request.DateTo,
            IsHalfDay = request.IsHalfDay,
            HalfDayPeriod = request.HalfDayPeriod,
            RequestedDays = requestedDays,
            Reason = request.Reason,
            Status = LeaveStatus.Pending,
            CurrentStep = 1,
            SubmittedAtUtc = DateTime.UtcNow
        };

        _dbContext.LeaveRequests.Add(leaveRequest);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.WriteAsync(
            "LeaveRequested",
            nameof(LeaveRequest),
            leaveRequest.Id.ToString(),
            null,
            new
            {
                leaveRequest.EmployeeId,
                leaveRequest.LeaveTypeId,
                leaveRequest.DateFrom,
                leaveRequest.DateTo,
                leaveRequest.RequestedDays,
                leaveRequest.Status
            },
            cancellationToken: cancellationToken);

        return await GetLeaveRequestDtoAsync(leaveRequest.Id, cancellationToken);
    }

    public async Task<IReadOnlyCollection<LeaveRequestDto>> GetMyRequestsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var employee = await _dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken)
            ?? throw new AppException("Employee profile not found.", 404);

        var requests = await _dbContext.LeaveRequests
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.LeaveType)
            .Where(x => x.EmployeeId == employee.Id)
            .OrderByDescending(x => x.SubmittedAtUtc)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IReadOnlyCollection<LeaveRequestDto>>(requests);
    }

    public async Task<IReadOnlyCollection<LeaveRequestDto>> GetPendingRequestsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var actorUser = await _userManager.Users.FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new AppException("User not found.", 404);

        var actorRoles = await _userManager.GetRolesAsync(actorUser);
        var actorEmployee = await _dbContext.Employees.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        var pending = await _dbContext.LeaveRequests
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.LeaveType)
            .Where(x => x.Status == LeaveStatus.Pending)
            .OrderBy(x => x.DateFrom)
            .ToListAsync(cancellationToken);

        var result = pending
            .Where(x => CanActorTakeAction(actorRoles.ToArray(), actorEmployee?.Id, x.Employee?.SupervisorId, x.CurrentStep))
            .ToList();

        return _mapper.Map<IReadOnlyCollection<LeaveRequestDto>>(result);
    }

    public async Task<LeaveRequestDto> ApproveAsync(Guid userId, Guid leaveRequestId, LeaveDecisionDto request, CancellationToken cancellationToken = default)
    {
        var actor = await GetActionActorAsync(userId, cancellationToken);
        var leaveRequest = await _dbContext.LeaveRequests
            .Include(x => x.Employee)
            .Include(x => x.LeaveType)
            .FirstOrDefaultAsync(x => x.Id == leaveRequestId, cancellationToken)
            ?? throw new AppException("Leave request not found.", 404);

        if (leaveRequest.Status != LeaveStatus.Pending)
        {
            throw new AppException("Only pending requests can be approved.");
        }

        if (!CanActorTakeAction(actor.Roles, actor.Employee?.Id, leaveRequest.Employee?.SupervisorId, leaveRequest.CurrentStep))
        {
            throw new AppException("You are not allowed to approve this request.", 403);
        }

        var beforeSnapshot = new { leaveRequest.Status, leaveRequest.CurrentStep, leaveRequest.FinalizedAtUtc };

        _dbContext.LeaveApprovals.Add(new LeaveApproval
        {
            LeaveRequestId = leaveRequest.Id,
            Step = leaveRequest.CurrentStep,
            ApproverEmployeeId = actor.Employee?.Id ?? throw new AppException("Approver employee profile is required."),
            Decision = ApprovalDecision.Approved,
            Comments = request.Comments,
            ActionAtUtc = DateTime.UtcNow
        });

        if (IsFinalApprovalStep(leaveRequest.CurrentStep))
        {
            leaveRequest.Status = LeaveStatus.Approved;
            leaveRequest.FinalizedAtUtc = DateTime.UtcNow;

            var balance = await GetOrCreateBalanceAsync(
                leaveRequest.EmployeeId,
                leaveRequest.LeaveType!,
                leaveRequest.DateFrom.Year,
                cancellationToken);

            if (balance.RemainingDays < leaveRequest.RequestedDays)
            {
                throw new AppException("Leave balance is no longer sufficient for approval.");
            }

            balance.UsedDays += leaveRequest.RequestedDays;
        }
        else
        {
            leaveRequest.CurrentStep += 1;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.WriteAsync(
            "LeaveApproved",
            nameof(LeaveRequest),
            leaveRequest.Id.ToString(),
            beforeSnapshot,
            new { leaveRequest.Status, leaveRequest.CurrentStep, leaveRequest.FinalizedAtUtc, request.Comments },
            cancellationToken: cancellationToken);

        return await GetLeaveRequestDtoAsync(leaveRequest.Id, cancellationToken);
    }

    public async Task<LeaveRequestDto> DenyAsync(Guid userId, Guid leaveRequestId, LeaveDecisionDto request, CancellationToken cancellationToken = default)
    {
        var actor = await GetActionActorAsync(userId, cancellationToken);
        var leaveRequest = await _dbContext.LeaveRequests
            .Include(x => x.Employee)
            .Include(x => x.LeaveType)
            .FirstOrDefaultAsync(x => x.Id == leaveRequestId, cancellationToken)
            ?? throw new AppException("Leave request not found.", 404);

        if (leaveRequest.Status != LeaveStatus.Pending)
        {
            throw new AppException("Only pending requests can be denied.");
        }

        if (!CanActorTakeAction(actor.Roles, actor.Employee?.Id, leaveRequest.Employee?.SupervisorId, leaveRequest.CurrentStep))
        {
            throw new AppException("You are not allowed to deny this request.", 403);
        }

        var beforeSnapshot = new { leaveRequest.Status, leaveRequest.CurrentStep, leaveRequest.FinalizedAtUtc };

        _dbContext.LeaveApprovals.Add(new LeaveApproval
        {
            LeaveRequestId = leaveRequest.Id,
            Step = leaveRequest.CurrentStep,
            ApproverEmployeeId = actor.Employee?.Id ?? throw new AppException("Approver employee profile is required."),
            Decision = ApprovalDecision.Denied,
            Comments = request.Comments,
            ActionAtUtc = DateTime.UtcNow
        });

        leaveRequest.Status = LeaveStatus.Denied;
        leaveRequest.FinalizedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.WriteAsync(
            "LeaveDenied",
            nameof(LeaveRequest),
            leaveRequest.Id.ToString(),
            beforeSnapshot,
            new { leaveRequest.Status, leaveRequest.CurrentStep, leaveRequest.FinalizedAtUtc, request.Comments },
            cancellationToken: cancellationToken);

        return await GetLeaveRequestDtoAsync(leaveRequest.Id, cancellationToken);
    }

    public async Task<LeaveRequestDto> CancelAsync(Guid userId, Guid leaveRequestId, CancellationToken cancellationToken = default)
    {
        var employee = await _dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken)
            ?? throw new AppException("Employee profile not found.", 404);

        var leaveRequest = await _dbContext.LeaveRequests
            .Include(x => x.LeaveType)
            .FirstOrDefaultAsync(x => x.Id == leaveRequestId && x.EmployeeId == employee.Id, cancellationToken)
            ?? throw new AppException("Leave request not found.", 404);

        if (leaveRequest.Status is LeaveStatus.Cancelled or LeaveStatus.Denied)
        {
            throw new AppException("Leave request is already finalized.");
        }

        var beforeSnapshot = new { leaveRequest.Status, leaveRequest.CancelledAtUtc };

        if (leaveRequest.Status == LeaveStatus.Approved)
        {
            var balance = await _dbContext.LeaveBalances
                .FirstOrDefaultAsync(x =>
                    x.EmployeeId == leaveRequest.EmployeeId &&
                    x.LeaveTypeId == leaveRequest.LeaveTypeId &&
                    x.Year == leaveRequest.DateFrom.Year,
                    cancellationToken)
                ?? throw new AppException("Leave balance not found.", 404);

            balance.UsedDays = Math.Max(0, balance.UsedDays - leaveRequest.RequestedDays);
        }

        leaveRequest.Status = LeaveStatus.Cancelled;
        leaveRequest.CancelledAtUtc = DateTime.UtcNow;
        leaveRequest.FinalizedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.WriteAsync(
            "LeaveCancelled",
            nameof(LeaveRequest),
            leaveRequest.Id.ToString(),
            beforeSnapshot,
            new { leaveRequest.Status, leaveRequest.CancelledAtUtc },
            cancellationToken: cancellationToken);

        return await GetLeaveRequestDtoAsync(leaveRequest.Id, cancellationToken);
    }

    public async Task<IReadOnlyCollection<LeaveBalanceDto>> GetMyBalancesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var employee = await _dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken)
            ?? throw new AppException("Employee profile not found.", 404);

        var balances = await _dbContext.LeaveBalances
            .AsNoTracking()
            .Include(x => x.LeaveType)
            .Where(x => x.EmployeeId == employee.Id)
            .OrderBy(x => x.Year)
            .ThenBy(x => x.LeaveType!.Name)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IReadOnlyCollection<LeaveBalanceDto>>(balances);
    }

    private bool CanActorTakeAction(IReadOnlyCollection<string> roles, Guid? actorEmployeeId, Guid? requestSupervisorId, int requestStep)
    {
        var isAdmin = roles.Contains(RoleConstants.Admin, StringComparer.OrdinalIgnoreCase);
        var isHr = roles.Contains(RoleConstants.Hr, StringComparer.OrdinalIgnoreCase);
        var isSupervisor = roles.Contains(RoleConstants.Supervisor, StringComparer.OrdinalIgnoreCase);

        if (isAdmin)
        {
            return true;
        }

        if (_workflowOptions.ApprovalMode == LeaveApprovalMode.OneStep)
        {
            return requestStep == 1 && (isHr || (isSupervisor && actorEmployeeId.HasValue && actorEmployeeId.Value == requestSupervisorId));
        }

        if (requestStep == 1)
        {
            return isSupervisor && actorEmployeeId.HasValue && actorEmployeeId.Value == requestSupervisorId;
        }

        if (requestStep == 2)
        {
            return isHr;
        }

        return false;
    }

    private bool IsFinalApprovalStep(int currentStep)
    {
        if (_workflowOptions.ApprovalMode == LeaveApprovalMode.OneStep)
        {
            return currentStep == 1;
        }

        return currentStep >= 2;
    }

    private async Task<LeaveRequestDto> GetLeaveRequestDtoAsync(Guid leaveRequestId, CancellationToken cancellationToken)
    {
        var leaveRequest = await _dbContext.LeaveRequests
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.LeaveType)
            .FirstOrDefaultAsync(x => x.Id == leaveRequestId, cancellationToken)
            ?? throw new AppException("Leave request not found.", 404);

        return _mapper.Map<LeaveRequestDto>(leaveRequest);
    }

    private async Task<LeaveBalance> GetOrCreateBalanceAsync(Guid employeeId, LeaveType leaveType, int year, CancellationToken cancellationToken)
    {
        var balance = await _dbContext.LeaveBalances
            .FirstOrDefaultAsync(x => x.EmployeeId == employeeId && x.LeaveTypeId == leaveType.Id && x.Year == year, cancellationToken);

        if (balance is not null)
        {
            return balance;
        }

        balance = new LeaveBalance
        {
            EmployeeId = employeeId,
            LeaveTypeId = leaveType.Id,
            Year = year,
            AllocatedDays = leaveType.DefaultAllocationDays,
            CarriedForwardDays = 0,
            UsedDays = 0
        };

        _dbContext.LeaveBalances.Add(balance);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return balance;
    }

    private async Task<(Employee? Employee, IReadOnlyCollection<string> Roles)> GetActionActorAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _userManager.Users.FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new AppException("User not found.", 404);

        var roles = await _userManager.GetRolesAsync(user);
        var employee = await _dbContext.Employees.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        return (employee, roles.ToArray());
    }
}
