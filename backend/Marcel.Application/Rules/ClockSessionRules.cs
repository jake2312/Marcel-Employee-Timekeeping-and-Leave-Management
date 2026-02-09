using Marcel.Domain.Entities;

namespace Marcel.Application.Rules;

public static class ClockSessionRules
{
    public static bool CanClockIn(IReadOnlyCollection<AttendanceSession> sessions)
        => sessions.All(x => x.ClockOutUtc.HasValue);

    public static bool CanClockOut(IReadOnlyCollection<AttendanceSession> sessions)
        => sessions.Any(x => !x.ClockOutUtc.HasValue);
}
