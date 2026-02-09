using Marcel.Application.DTOs.Reports;

namespace Marcel.Application.Interfaces;

public interface IReportsService
{
    Task<(IReadOnlyCollection<AttendanceReportRowDto> rows, int totalCount)> GetAttendanceReportAsync(AttendanceReportFilterDto filter, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<LateUndertimeReportRowDto>> GetLateUndertimeReportAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
    Task<string> BuildAttendanceCsvAsync(IReadOnlyCollection<AttendanceReportRowDto> rows, CancellationToken cancellationToken = default);
}
