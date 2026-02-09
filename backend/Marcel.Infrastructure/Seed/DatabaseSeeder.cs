using Marcel.Application.Rules;
using Marcel.Domain.Constants;
using Marcel.Domain.Entities;
using Marcel.Domain.Enums;
using Marcel.Infrastructure.Identity;
using Marcel.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Marcel.Infrastructure.Seed;

public class DatabaseSeeder : IDatabaseSeeder
{
    private readonly MarcelDbContext _dbContext;
    private readonly UserManager<AppUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        MarcelDbContext dbContext,
        UserManager<AppUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        ILogger<DatabaseSeeder> logger)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _roleManager = roleManager;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await EnsureRolesAsync();

        var departments = await SeedDepartmentsAsync(cancellationToken);
        var shifts = await SeedShiftsAsync(cancellationToken);
        var leaveTypes = await SeedLeaveTypesAsync(cancellationToken);

        var seedUsers = BuildSeedUsers();
        var createdEmployees = new Dictionary<string, Employee>(StringComparer.OrdinalIgnoreCase);

        foreach (var seedUser in seedUsers)
        {
            var employee = await EnsureUserAndEmployeeAsync(seedUser, departments, shifts, cancellationToken);
            createdEmployees[seedUser.Email] = employee;
        }

        foreach (var seedUser in seedUsers.Where(x => !string.IsNullOrWhiteSpace(x.SupervisorEmail)))
        {
            var employee = createdEmployees[seedUser.Email];
            var supervisor = createdEmployees[seedUser.SupervisorEmail!];
            employee.SupervisorId = supervisor.Id;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await SeedLeaveBalancesAsync(createdEmployees.Values.ToList(), leaveTypes, cancellationToken);
        await SeedAttendanceSamplesAsync(createdEmployees.Values.ToList(), shifts, cancellationToken);
        await SeedLeaveRequestsAsync(createdEmployees.Values.ToList(), leaveTypes, cancellationToken);

        _logger.LogInformation("Database seeding completed.");
    }

    private async Task EnsureRolesAsync()
    {
        foreach (var role in RoleConstants.All)
        {
            if (!await _roleManager.RoleExistsAsync(role))
            {
                await _roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
        }
    }

    private async Task<Dictionary<string, Department>> SeedDepartmentsAsync(CancellationToken cancellationToken)
    {
        var seeds = new[]
        {
            new Department { Name = "Operations", Code = "OPS", IsActive = true },
            new Department { Name = "Engineering", Code = "ENG", IsActive = true }
        };

        foreach (var seed in seeds)
        {
            if (!await _dbContext.Departments.AnyAsync(x => x.Code == seed.Code, cancellationToken))
            {
                _dbContext.Departments.Add(seed);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await _dbContext.Departments.ToDictionaryAsync(x => x.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);
    }

    private async Task<Dictionary<string, Shift>> SeedShiftsAsync(CancellationToken cancellationToken)
    {
        var seeds = new[]
        {
            new Shift
            {
                Name = "Day Shift",
                StartTime = new TimeSpan(8, 0, 0),
                EndTime = new TimeSpan(17, 0, 0),
                GracePeriodMinutes = 10,
                RequiredMinutes = 480,
                IsActive = true
            },
            new Shift
            {
                Name = "Night Shift",
                StartTime = new TimeSpan(22, 0, 0),
                EndTime = new TimeSpan(6, 0, 0),
                GracePeriodMinutes = 10,
                RequiredMinutes = 480,
                IsActive = true
            }
        };

        foreach (var seed in seeds)
        {
            if (!await _dbContext.Shifts.AnyAsync(x => x.Name == seed.Name, cancellationToken))
            {
                _dbContext.Shifts.Add(seed);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await _dbContext.Shifts.ToDictionaryAsync(x => x.Name, StringComparer.OrdinalIgnoreCase, cancellationToken);
    }

    private async Task<List<LeaveType>> SeedLeaveTypesAsync(CancellationToken cancellationToken)
    {
        var seeds = new[]
        {
            new LeaveType { Name = "Vacation Leave", Code = "VL", DefaultAllocationDays = 12, IsActive = true },
            new LeaveType { Name = "Sick Leave", Code = "SL", DefaultAllocationDays = 10, IsActive = true },
            new LeaveType { Name = "Emergency Leave", Code = "EL", DefaultAllocationDays = 5, IsActive = true }
        };

        foreach (var seed in seeds)
        {
            if (!await _dbContext.LeaveTypes.AnyAsync(x => x.Code == seed.Code, cancellationToken))
            {
                _dbContext.LeaveTypes.Add(seed);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await _dbContext.LeaveTypes.ToListAsync(cancellationToken);
    }

    private async Task<Employee> EnsureUserAndEmployeeAsync(
        SeedUser seed,
        Dictionary<string, Department> departments,
        Dictionary<string, Shift> shifts,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(seed.Email);
        if (user is null)
        {
            user = new AppUser
            {
                UserName = seed.Email,
                Email = seed.Email,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, seed.Password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Failed to seed user {seed.Email}: {string.Join(", ", result.Errors.Select(x => x.Description))}");
            }
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        var rolesToAdd = seed.Roles.Except(currentRoles, StringComparer.OrdinalIgnoreCase).ToList();
        if (rolesToAdd.Count != 0)
        {
            await _userManager.AddToRolesAsync(user, rolesToAdd);
        }

        var rolesToRemove = currentRoles.Except(seed.Roles, StringComparer.OrdinalIgnoreCase).ToList();
        if (rolesToRemove.Count != 0)
        {
            await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
        }

        var employee = await _dbContext.Employees.FirstOrDefaultAsync(x => x.UserId == user.Id, cancellationToken);
        if (employee is null)
        {
            employee = new Employee
            {
                UserId = user.Id,
                EmployeeCode = seed.EmployeeCode,
                FirstName = seed.FirstName,
                LastName = seed.LastName,
                Email = seed.Email,
                DepartmentId = departments[seed.DepartmentCode].Id,
                ShiftId = shifts[seed.ShiftName].Id,
                EmploymentStatus = EmploymentStatus.Active,
                DateHiredUtc = DateTime.UtcNow.AddYears(-1)
            };

            _dbContext.Employees.Add(employee);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        else
        {
            employee.EmployeeCode = seed.EmployeeCode;
            employee.FirstName = seed.FirstName;
            employee.LastName = seed.LastName;
            employee.Email = seed.Email;
            employee.DepartmentId = departments[seed.DepartmentCode].Id;
            employee.ShiftId = shifts[seed.ShiftName].Id;
        }

        return employee;
    }

    private async Task SeedLeaveBalancesAsync(IReadOnlyCollection<Employee> employees, IReadOnlyCollection<LeaveType> leaveTypes, CancellationToken cancellationToken)
    {
        var year = DateTime.UtcNow.Year;

        foreach (var employee in employees)
        {
            foreach (var leaveType in leaveTypes)
            {
                var exists = await _dbContext.LeaveBalances.AnyAsync(x =>
                    x.EmployeeId == employee.Id &&
                    x.LeaveTypeId == leaveType.Id &&
                    x.Year == year,
                    cancellationToken);

                if (exists)
                {
                    continue;
                }

                _dbContext.LeaveBalances.Add(new LeaveBalance
                {
                    EmployeeId = employee.Id,
                    LeaveTypeId = leaveType.Id,
                    Year = year,
                    AllocatedDays = leaveType.DefaultAllocationDays,
                    CarriedForwardDays = 0,
                    UsedDays = 0
                });
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedAttendanceSamplesAsync(IReadOnlyCollection<Employee> employees, Dictionary<string, Shift> shifts, CancellationToken cancellationToken)
    {
        if (await _dbContext.AttendanceSessions.AnyAsync(cancellationToken))
        {
            return;
        }

        var random = new Random(42);
        var referenceDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var trackedEmployees = employees.Where(x => !x.EmployeeCode.StartsWith("ADM", StringComparison.OrdinalIgnoreCase) && !x.EmployeeCode.StartsWith("HR", StringComparison.OrdinalIgnoreCase)).ToList();

        foreach (var employee in trackedEmployees)
        {
            var shift = employee.ShiftId == shifts["Night Shift"].Id ? shifts["Night Shift"] : shifts["Day Shift"];

            for (var dayOffset = 14; dayOffset >= 1; dayOffset--)
            {
                var workDate = referenceDate.AddDays(-dayOffset);

                if (workDate.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday && random.NextDouble() > 0.2)
                {
                    continue;
                }

                var isNight = shift.EndTime <= shift.StartTime;
                var shiftStart = workDate.ToDateTime(TimeOnly.FromTimeSpan(shift.StartTime), DateTimeKind.Utc);
                var shiftEnd = isNight
                    ? workDate.AddDays(1).ToDateTime(TimeOnly.FromTimeSpan(shift.EndTime), DateTimeKind.Utc)
                    : workDate.ToDateTime(TimeOnly.FromTimeSpan(shift.EndTime), DateTimeKind.Utc);

                var lateBy = random.Next(0, 31);
                var undertimeBy = random.Next(0, 91);

                var clockIn = shiftStart.AddMinutes(lateBy);
                var clockOut = shiftEnd.AddMinutes(-undertimeBy + random.Next(0, 60));

                if (clockOut <= clockIn)
                {
                    clockOut = clockIn.AddHours(6);
                }

                var shouldLeaveOpen = employee == trackedEmployees.First() && dayOffset == 1;

                var session = new AttendanceSession
                {
                    EmployeeId = employee.Id,
                    WorkDate = workDate,
                    ClockInUtc = clockIn,
                    ClockOutUtc = shouldLeaveOpen ? null : clockOut,
                    Method = "web",
                    ClockInDeviceInfo = "Seeded browser",
                    ClockOutDeviceInfo = shouldLeaveOpen ? null : "Seeded browser",
                    Notes = shouldLeaveOpen ? "Open session for manual close demo." : "Seeded attendance",
                    Status = shouldLeaveOpen ? AttendanceSessionStatus.Open : AttendanceSessionStatus.Closed,
                    IsManuallyClosed = false
                };

                _dbContext.AttendanceSessions.Add(session);
                _dbContext.AttendanceLogs.Add(new AttendanceLog
                {
                    EmployeeId = employee.Id,
                    Session = session,
                    EventType = AttendanceEventType.ClockIn,
                    TimestampUtc = clockIn,
                    Method = "web",
                    DeviceInfo = "Seeded browser",
                    Notes = "Clock in"
                });

                if (!shouldLeaveOpen)
                {
                    _dbContext.AttendanceLogs.Add(new AttendanceLog
                    {
                        EmployeeId = employee.Id,
                        Session = session,
                        EventType = AttendanceEventType.ClockOut,
                        TimestampUtc = clockOut,
                        Method = "web",
                        DeviceInfo = "Seeded browser",
                        Notes = "Clock out"
                    });
                }

                var workedMinutes = shouldLeaveOpen ? 0 : (int)(clockOut - clockIn).TotalMinutes;
                var lateMinutes = Math.Max(0, lateBy - shift.GracePeriodMinutes);
                var undertimeMinutes = shouldLeaveOpen ? shift.RequiredMinutes : Math.Max(0, shift.RequiredMinutes - workedMinutes);
                var overtimeMinutes = shouldLeaveOpen ? 0 : Math.Max(0, workedMinutes - shift.RequiredMinutes);

                _dbContext.AttendanceDailySummaries.Add(new AttendanceDailySummary
                {
                    EmployeeId = employee.Id,
                    WorkDate = workDate,
                    TotalWorkedMinutes = Math.Max(0, workedMinutes),
                    BreakMinutes = 0,
                    LateMinutes = lateMinutes,
                    UndertimeMinutes = undertimeMinutes,
                    OvertimeMinutes = overtimeMinutes,
                    Status = shouldLeaveOpen ? AttendanceDayStatus.Incomplete : AttendanceDayStatus.Present
                });
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedLeaveRequestsAsync(IReadOnlyCollection<Employee> employees, IReadOnlyCollection<LeaveType> leaveTypes, CancellationToken cancellationToken)
    {
        if (await _dbContext.LeaveRequests.AnyAsync(cancellationToken))
        {
            return;
        }

        var employeeList = employees.Where(x => x.EmployeeCode.StartsWith("EMP", StringComparison.OrdinalIgnoreCase)).ToList();
        if (employeeList.Count < 4)
        {
            return;
        }

        var hr = employees.FirstOrDefault(x => x.EmployeeCode.StartsWith("HR", StringComparison.OrdinalIgnoreCase));
        if (hr is null)
        {
            return;
        }

        var vacation = leaveTypes.First(x => x.Code == "VL");
        var sick = leaveTypes.First(x => x.Code == "SL");
        var emergency = leaveTypes.First(x => x.Code == "EL");

        var now = DateOnly.FromDateTime(DateTime.UtcNow);

        var approvedRequest = new LeaveRequest
        {
            EmployeeId = employeeList[0].Id,
            LeaveTypeId = vacation.Id,
            DateFrom = now.AddDays(-10),
            DateTo = now.AddDays(-8),
            IsHalfDay = false,
            RequestedDays = 3,
            Reason = "Seeded approved vacation leave.",
            Status = LeaveStatus.Approved,
            CurrentStep = 2,
            SubmittedAtUtc = DateTime.UtcNow.AddDays(-15),
            FinalizedAtUtc = DateTime.UtcNow.AddDays(-11)
        };

        var pendingRequest = new LeaveRequest
        {
            EmployeeId = employeeList[1].Id,
            LeaveTypeId = sick.Id,
            DateFrom = now.AddDays(2),
            DateTo = now.AddDays(3),
            IsHalfDay = false,
            RequestedDays = 2,
            Reason = "Seeded pending sick leave.",
            Status = LeaveStatus.Pending,
            CurrentStep = 1,
            SubmittedAtUtc = DateTime.UtcNow.AddDays(-1)
        };

        var deniedRequest = new LeaveRequest
        {
            EmployeeId = employeeList[2].Id,
            LeaveTypeId = emergency.Id,
            DateFrom = now.AddDays(-5),
            DateTo = now.AddDays(-5),
            IsHalfDay = true,
            HalfDayPeriod = HalfDayPeriod.Morning,
            RequestedDays = 0.5m,
            Reason = "Seeded denied emergency leave.",
            Status = LeaveStatus.Denied,
            CurrentStep = 1,
            SubmittedAtUtc = DateTime.UtcNow.AddDays(-6),
            FinalizedAtUtc = DateTime.UtcNow.AddDays(-5)
        };

        _dbContext.LeaveRequests.AddRange(approvedRequest, pendingRequest, deniedRequest);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var supervisorForApproved = employees.FirstOrDefault(x => x.Id == employeeList[0].SupervisorId);
        if (supervisorForApproved is not null)
        {
            _dbContext.LeaveApprovals.Add(new LeaveApproval
            {
                LeaveRequestId = approvedRequest.Id,
                Step = 1,
                ApproverEmployeeId = supervisorForApproved.Id,
                Decision = ApprovalDecision.Approved,
                Comments = "Approved by supervisor (seed).",
                ActionAtUtc = DateTime.UtcNow.AddDays(-12)
            });
        }

        _dbContext.LeaveApprovals.Add(new LeaveApproval
        {
            LeaveRequestId = approvedRequest.Id,
            Step = 2,
            ApproverEmployeeId = hr.Id,
            Decision = ApprovalDecision.Approved,
            Comments = "Approved by HR (seed).",
            ActionAtUtc = DateTime.UtcNow.AddDays(-11)
        });

        var supervisorForDenied = employees.FirstOrDefault(x => x.Id == employeeList[2].SupervisorId);
        if (supervisorForDenied is not null)
        {
            _dbContext.LeaveApprovals.Add(new LeaveApproval
            {
                LeaveRequestId = deniedRequest.Id,
                Step = 1,
                ApproverEmployeeId = supervisorForDenied.Id,
                Decision = ApprovalDecision.Denied,
                Comments = "Denied by supervisor (seed).",
                ActionAtUtc = DateTime.UtcNow.AddDays(-5)
            });
        }

        var approvedBalance = await _dbContext.LeaveBalances.FirstOrDefaultAsync(x =>
            x.EmployeeId == approvedRequest.EmployeeId &&
            x.LeaveTypeId == approvedRequest.LeaveTypeId &&
            x.Year == approvedRequest.DateFrom.Year,
            cancellationToken);

        if (approvedBalance is not null)
        {
            approvedBalance.UsedDays += approvedRequest.RequestedDays;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IReadOnlyCollection<SeedUser> BuildSeedUsers()
    {
        const string password = "Passw0rd!";

        return new List<SeedUser>
        {
            new("marcel.admin@demo.local", password, "Alex", "Admin", "ADM-001", "OPS", "Day Shift", null, [RoleConstants.Admin]),
            new("marcel.hr@demo.local", password, "Hannah", "HR", "HR-001", "OPS", "Day Shift", null, [RoleConstants.Hr]),
            new("supervisor.ops@demo.local", password, "Oscar", "Supervisor", "SUP-OPS-001", "OPS", "Day Shift", null, [RoleConstants.Supervisor]),
            new("supervisor.eng@demo.local", password, "Emma", "Supervisor", "SUP-ENG-001", "ENG", "Night Shift", null, [RoleConstants.Supervisor]),
            new("employee.ops1@demo.local", password, "Olivia", "OpsOne", "EMP-OPS-001", "OPS", "Day Shift", "supervisor.ops@demo.local", [RoleConstants.Employee]),
            new("employee.ops2@demo.local", password, "Owen", "OpsTwo", "EMP-OPS-002", "OPS", "Day Shift", "supervisor.ops@demo.local", [RoleConstants.Employee]),
            new("employee.ops3@demo.local", password, "Ophelia", "OpsThree", "EMP-OPS-003", "OPS", "Night Shift", "supervisor.ops@demo.local", [RoleConstants.Employee]),
            new("employee.eng1@demo.local", password, "Ethan", "EngOne", "EMP-ENG-001", "ENG", "Day Shift", "supervisor.eng@demo.local", [RoleConstants.Employee]),
            new("employee.eng2@demo.local", password, "Elena", "EngTwo", "EMP-ENG-002", "ENG", "Night Shift", "supervisor.eng@demo.local", [RoleConstants.Employee]),
            new("employee.eng3@demo.local", password, "Eli", "EngThree", "EMP-ENG-003", "ENG", "Day Shift", "supervisor.eng@demo.local", [RoleConstants.Employee])
        };
    }

    private sealed record SeedUser(
        string Email,
        string Password,
        string FirstName,
        string LastName,
        string EmployeeCode,
        string DepartmentCode,
        string ShiftName,
        string? SupervisorEmail,
        IReadOnlyCollection<string> Roles);
}
