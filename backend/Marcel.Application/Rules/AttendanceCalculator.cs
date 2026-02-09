using Marcel.Domain.Entities;
using Marcel.Domain.Enums;

namespace Marcel.Application.Rules;

public static class AttendanceCalculator
{
    public static DateOnly ResolveWorkDate(DateTime timestampUtc, Shift shift)
    {
        if (!SpansMidnight(shift))
        {
            return DateOnly.FromDateTime(timestampUtc);
        }

        return timestampUtc.TimeOfDay < shift.EndTime
            ? DateOnly.FromDateTime(timestampUtc.AddDays(-1))
            : DateOnly.FromDateTime(timestampUtc);
    }

    public static AttendanceComputationResult Compute(
        Shift shift,
        DateOnly workDate,
        IReadOnlyCollection<AttendanceSession> sessions,
        IReadOnlyCollection<AttendanceLog> logs)
    {
        var closedSessions = sessions.Where(x => x.ClockOutUtc.HasValue).ToList();
        var breakMinutes = CalculateBreakMinutes(logs);
        var workedMinutes = closedSessions.Sum(x => (int)Math.Max(0, (x.ClockOutUtc!.Value - x.ClockInUtc).TotalMinutes));
        workedMinutes = Math.Max(0, workedMinutes - breakMinutes);

        var shiftStartUtc = workDate.ToDateTime(TimeOnly.FromTimeSpan(shift.StartTime), DateTimeKind.Utc);
        var graceBoundary = shiftStartUtc.AddMinutes(shift.GracePeriodMinutes);

        var earliestClockIn = sessions.OrderBy(x => x.ClockInUtc).FirstOrDefault()?.ClockInUtc;
        var lateMinutes = earliestClockIn.HasValue && earliestClockIn.Value > graceBoundary
            ? (int)(earliestClockIn.Value - graceBoundary).TotalMinutes
            : 0;

        var undertimeMinutes = Math.Max(0, shift.RequiredMinutes - workedMinutes);
        var overtimeMinutes = Math.Max(0, workedMinutes - shift.RequiredMinutes);

        var hasOpenSession = sessions.Any(x => x.Status == AttendanceSessionStatus.Open);
        var status = hasOpenSession ? AttendanceDayStatus.Incomplete : (workedMinutes > 0 ? AttendanceDayStatus.Present : AttendanceDayStatus.Absent);

        return new AttendanceComputationResult(
            workedMinutes,
            breakMinutes,
            lateMinutes,
            undertimeMinutes,
            overtimeMinutes,
            status);
    }

    private static int CalculateBreakMinutes(IEnumerable<AttendanceLog> logs)
    {
        var ordered = logs
            .Where(x => x.EventType is AttendanceEventType.BreakStart or AttendanceEventType.BreakEnd)
            .OrderBy(x => x.TimestampUtc)
            .ToList();

        DateTime? openBreak = null;
        var total = 0;

        foreach (var log in ordered)
        {
            if (log.EventType == AttendanceEventType.BreakStart)
            {
                openBreak = log.TimestampUtc;
                continue;
            }

            if (log.EventType == AttendanceEventType.BreakEnd && openBreak.HasValue)
            {
                total += (int)Math.Max(0, (log.TimestampUtc - openBreak.Value).TotalMinutes);
                openBreak = null;
            }
        }

        return total;
    }

    private static bool SpansMidnight(Shift shift) => shift.EndTime <= shift.StartTime;
}
