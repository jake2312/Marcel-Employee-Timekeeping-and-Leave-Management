using AutoMapper;
using Marcel.Application.Common;
using Marcel.Application.DTOs.Timekeeping;
using Marcel.Application.Interfaces;
using Marcel.Application.Rules;
using Marcel.Domain.Entities;
using Marcel.Domain.Enums;
using Marcel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Marcel.Infrastructure.Services;

public class TimekeepingService : ITimekeepingService
{
    private readonly MarcelDbContext _dbContext;
    private readonly IMapper _mapper;
    private readonly IAuditService _auditService;

    public TimekeepingService(MarcelDbContext dbContext, IMapper mapper, IAuditService auditService)
    {
        _dbContext = dbContext;
        _mapper = mapper;
        _auditService = auditService;
    }

    public async Task<AttendanceSessionDto> ClockInAsync(Guid userId, ClockInRequestDto request, CancellationToken cancellationToken = default)
    {
        var employee = await GetEmployeeByUserIdAsync(userId, cancellationToken);

        var hasOpenSession = await _dbContext.AttendanceSessions
            .AnyAsync(x => x.EmployeeId == employee.Id && x.Status == AttendanceSessionStatus.Open, cancellationToken);

        if (hasOpenSession)
        {
            throw new AppException("Clock-in denied. You already have an open session.");
        }

        var nowUtc = DateTime.UtcNow;
        var workDate = AttendanceCalculator.ResolveWorkDate(nowUtc, employee.Shift!);

        var session = new AttendanceSession
        {
            EmployeeId = employee.Id,
            WorkDate = workDate,
            ClockInUtc = nowUtc,
            Method = string.IsNullOrWhiteSpace(request.Method) ? "web" : request.Method,
            ClockInDeviceInfo = request.DeviceInfo,
            Notes = request.Notes,
            Status = AttendanceSessionStatus.Open
        };

        _dbContext.AttendanceSessions.Add(session);
        _dbContext.AttendanceLogs.Add(new AttendanceLog
        {
            EmployeeId = employee.Id,
            Session = session,
            EventType = AttendanceEventType.ClockIn,
            TimestampUtc = nowUtc,
            DeviceInfo = request.DeviceInfo,
            Method = session.Method,
            Notes = request.Notes
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await UpsertDailySummaryAsync(employee, workDate, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return _mapper.Map<AttendanceSessionDto>(session);
    }

    public async Task<AttendanceSessionDto> ClockOutAsync(Guid userId, ClockOutRequestDto request, CancellationToken cancellationToken = default)
    {
        var employee = await GetEmployeeByUserIdAsync(userId, cancellationToken);

        var session = await _dbContext.AttendanceSessions
            .OrderByDescending(x => x.ClockInUtc)
            .FirstOrDefaultAsync(x => x.EmployeeId == employee.Id && x.Status == AttendanceSessionStatus.Open, cancellationToken)
            ?? throw new AppException("Clock-out denied. No open session found.");

        var nowUtc = DateTime.UtcNow;
        if (nowUtc < session.ClockInUtc)
        {
            throw new AppException("Invalid clock-out time.");
        }

        session.ClockOutUtc = nowUtc;
        session.Status = AttendanceSessionStatus.Closed;
        session.ClockOutDeviceInfo = request.DeviceInfo;

        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            session.Notes = string.IsNullOrWhiteSpace(session.Notes) ? request.Notes : $"{session.Notes} | {request.Notes}";
        }

        _dbContext.AttendanceLogs.Add(new AttendanceLog
        {
            EmployeeId = employee.Id,
            SessionId = session.Id,
            EventType = AttendanceEventType.ClockOut,
            TimestampUtc = nowUtc,
            DeviceInfo = request.DeviceInfo,
            Method = string.IsNullOrWhiteSpace(request.Method) ? session.Method : request.Method,
            Notes = request.Notes
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await UpsertDailySummaryAsync(employee, session.WorkDate, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return _mapper.Map<AttendanceSessionDto>(session);
    }

    public async Task<IReadOnlyCollection<AttendanceSessionDto>> GetMySessionsAsync(Guid userId, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var employee = await _dbContext.Employees.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken)
            ?? throw new AppException("Employee profile not found.", 404);

        return await GetEmployeeSessionsAsync(employee.Id, from, to, cancellationToken);
    }

    public async Task<IReadOnlyCollection<AttendanceSessionDto>> GetEmployeeSessionsAsync(Guid employeeId, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var sessions = await _dbContext.AttendanceSessions
            .AsNoTracking()
            .Where(x => x.EmployeeId == employeeId && x.ClockInUtc >= from && x.ClockInUtc <= to)
            .OrderByDescending(x => x.ClockInUtc)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IReadOnlyCollection<AttendanceSessionDto>>(sessions);
    }

    public async Task<AttendanceSessionDto> CloseOpenSessionAsync(Guid actorUserId, CloseOpenSessionRequestDto request, CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.AttendanceSessions
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Shift)
            .OrderByDescending(x => x.ClockInUtc)
            .FirstOrDefaultAsync(x => x.EmployeeId == request.EmployeeId && x.Status == AttendanceSessionStatus.Open, cancellationToken)
            ?? throw new AppException("No open session found for employee.", 404);

        var employee = session.Employee ?? throw new AppException("Employee record is missing.", 404);
        if (employee.Shift is null)
        {
            throw new AppException("Employee shift is not assigned.");
        }

        var actorEmployee = await _dbContext.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == actorUserId, cancellationToken);

        var beforeSnapshot = new
        {
            session.Id,
            session.ClockInUtc,
            session.ClockOutUtc,
            session.Status,
            session.IsManuallyClosed,
            session.ClosedReason
        };

        var closeTime = request.ClockOutUtc ?? DateTime.UtcNow;
        if (closeTime < session.ClockInUtc)
        {
            throw new AppException("Clock-out time cannot be earlier than clock-in.");
        }

        session.ClockOutUtc = closeTime;
        session.Status = AttendanceSessionStatus.Closed;
        session.IsManuallyClosed = true;
        session.ClosedByEmployeeId = actorEmployee?.Id;
        session.ClosedReason = request.Reason;

        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            session.Notes = string.IsNullOrWhiteSpace(session.Notes) ? request.Notes : $"{session.Notes} | {request.Notes}";
        }

        _dbContext.AttendanceLogs.Add(new AttendanceLog
        {
            EmployeeId = session.EmployeeId,
            SessionId = session.Id,
            EventType = AttendanceEventType.ManualClose,
            TimestampUtc = closeTime,
            Method = "web",
            Notes = request.Reason,
            DeviceInfo = "HR/Admin Override"
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await UpsertDailySummaryAsync(employee, session.WorkDate, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditService.WriteAsync(
            "AttendanceManualClose",
            nameof(AttendanceSession),
            session.Id.ToString(),
            beforeSnapshot,
            new
            {
                session.Id,
                session.ClockInUtc,
                session.ClockOutUtc,
                session.Status,
                session.IsManuallyClosed,
                session.ClosedReason,
                session.ClosedByEmployeeId
            },
            cancellationToken: cancellationToken);

        return _mapper.Map<AttendanceSessionDto>(session);
    }

    private async Task<Employee> GetEmployeeByUserIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        var employee = await _dbContext.Employees
            .Include(x => x.Shift)
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken)
            ?? throw new AppException("Employee profile not found.", 404);

        if (employee.Shift is null)
        {
            throw new AppException("Employee shift is not assigned.");
        }

        return employee;
    }

    private async Task UpsertDailySummaryAsync(Employee employee, DateOnly workDate, CancellationToken cancellationToken)
    {
        var sessions = await _dbContext.AttendanceSessions
            .AsNoTracking()
            .Where(x => x.EmployeeId == employee.Id && x.WorkDate == workDate)
            .OrderBy(x => x.ClockInUtc)
            .ToListAsync(cancellationToken);

        var sessionIds = sessions.Select(x => x.Id).ToArray();

        var logs = await _dbContext.AttendanceLogs
            .AsNoTracking()
            .Where(x => x.SessionId.HasValue && sessionIds.Contains(x.SessionId.Value))
            .ToListAsync(cancellationToken);

        var result = AttendanceCalculator.Compute(employee.Shift!, workDate, sessions, logs);

        var summary = await _dbContext.AttendanceDailySummaries
            .FirstOrDefaultAsync(x => x.EmployeeId == employee.Id && x.WorkDate == workDate, cancellationToken);

        if (summary is null)
        {
            _dbContext.AttendanceDailySummaries.Add(new AttendanceDailySummary
            {
                EmployeeId = employee.Id,
                WorkDate = workDate,
                TotalWorkedMinutes = result.WorkedMinutes,
                BreakMinutes = result.BreakMinutes,
                LateMinutes = result.LateMinutes,
                UndertimeMinutes = result.UndertimeMinutes,
                OvertimeMinutes = result.OvertimeMinutes,
                Status = result.DayStatus
            });

            return;
        }

        summary.TotalWorkedMinutes = result.WorkedMinutes;
        summary.BreakMinutes = result.BreakMinutes;
        summary.LateMinutes = result.LateMinutes;
        summary.UndertimeMinutes = result.UndertimeMinutes;
        summary.OvertimeMinutes = result.OvertimeMinutes;
        summary.Status = result.DayStatus;
    }
}
