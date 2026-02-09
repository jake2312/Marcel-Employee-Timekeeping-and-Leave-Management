using Marcel.Application.DTOs.Timekeeping;

namespace Marcel.Application.Interfaces;

public interface ITimekeepingService
{
    Task<AttendanceSessionDto> ClockInAsync(Guid userId, ClockInRequestDto request, CancellationToken cancellationToken = default);
    Task<AttendanceSessionDto> ClockOutAsync(Guid userId, ClockOutRequestDto request, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<AttendanceSessionDto>> GetMySessionsAsync(Guid userId, DateTime from, DateTime to, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<AttendanceSessionDto>> GetEmployeeSessionsAsync(Guid employeeId, DateTime from, DateTime to, CancellationToken cancellationToken = default);
    Task<AttendanceSessionDto> CloseOpenSessionAsync(Guid actorUserId, CloseOpenSessionRequestDto request, CancellationToken cancellationToken = default);
}
