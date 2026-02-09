using System.Globalization;
using CsvHelper;
using Marcel.Application.DTOs.Reports;
using Marcel.Application.Interfaces;
using Marcel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Marcel.Infrastructure.Services;

public class ReportsService : IReportsService
{
    private readonly MarcelDbContext _dbContext;

    public ReportsService(MarcelDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(IReadOnlyCollection<AttendanceReportRowDto> rows, int totalCount)> GetAttendanceReportAsync(AttendanceReportFilterDto filter, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.AttendanceDailySummaries
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Where(x => x.WorkDate >= filter.From && x.WorkDate <= filter.To)
            .AsQueryable();

        if (filter.DepartmentId.HasValue)
        {
            query = query.Where(x => x.Employee!.DepartmentId == filter.DepartmentId.Value);
        }

        if (filter.EmployeeId.HasValue)
        {
            query = query.Where(x => x.EmployeeId == filter.EmployeeId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(x => x.WorkDate)
            .ThenBy(x => x.Employee!.LastName)
            .Skip((filter.PageNumber - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(x => new AttendanceReportRowDto
            {
                EmployeeId = x.EmployeeId,
                EmployeeCode = x.Employee!.EmployeeCode,
                EmployeeName = x.Employee.FirstName + " " + x.Employee.LastName,
                DepartmentName = x.Employee.Department!.Name,
                WorkDate = x.WorkDate,
                TotalWorkedMinutes = x.TotalWorkedMinutes,
                LateMinutes = x.LateMinutes,
                UndertimeMinutes = x.UndertimeMinutes,
                OvertimeMinutes = x.OvertimeMinutes,
                Status = x.Status.ToString()
            })
            .ToListAsync(cancellationToken);

        return (rows, totalCount);
    }

    public async Task<IReadOnlyCollection<LateUndertimeReportRowDto>> GetLateUndertimeReportAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var summaries = await _dbContext.AttendanceDailySummaries
            .AsNoTracking()
            .Include(x => x.Employee)
            .Where(x => x.WorkDate >= from && x.WorkDate <= to)
            .ToListAsync(cancellationToken);

        var result = summaries
            .Where(x => x.Employee is not null)
            .GroupBy(x => new
            {
                x.EmployeeId,
                x.Employee!.EmployeeCode,
                Name = x.Employee.FirstName + " " + x.Employee.LastName
            })
            .Select(group => new LateUndertimeReportRowDto
            {
                EmployeeId = group.Key.EmployeeId,
                EmployeeCode = group.Key.EmployeeCode,
                EmployeeName = group.Key.Name,
                TotalLateMinutes = group.Sum(x => x.LateMinutes),
                TotalUndertimeMinutes = group.Sum(x => x.UndertimeMinutes),
                IncompleteDays = group.Count(x => x.Status == Domain.Enums.AttendanceDayStatus.Incomplete)
            })
            .OrderByDescending(x => x.TotalLateMinutes)
            .ThenByDescending(x => x.TotalUndertimeMinutes)
            .ToList();

        return result;
    }

    public Task<string> BuildAttendanceCsvAsync(IReadOnlyCollection<AttendanceReportRowDto> rows, CancellationToken cancellationToken = default)
    {
        using var writer = new StringWriter();
        using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);

        csv.WriteRecords(rows);
        writer.Flush();

        return Task.FromResult(writer.ToString());
    }
}
