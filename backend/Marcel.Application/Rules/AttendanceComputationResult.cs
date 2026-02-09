using Marcel.Domain.Enums;

namespace Marcel.Application.Rules;

public sealed record AttendanceComputationResult(
    int WorkedMinutes,
    int BreakMinutes,
    int LateMinutes,
    int UndertimeMinutes,
    int OvertimeMinutes,
    AttendanceDayStatus DayStatus);
