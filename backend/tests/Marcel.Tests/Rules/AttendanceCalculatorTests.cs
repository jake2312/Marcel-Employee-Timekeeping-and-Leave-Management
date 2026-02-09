using FluentAssertions;
using Marcel.Application.Rules;
using Marcel.Domain.Entities;
using Marcel.Domain.Enums;

namespace Marcel.Tests.Rules;

public class AttendanceCalculatorTests
{
    [Fact]
    public void Compute_ShouldCalculateLateAndWorkedMinutes_ForDayShift()
    {
        var shift = new Shift
        {
            Name = "Day Shift",
            StartTime = new TimeSpan(8, 0, 0),
            EndTime = new TimeSpan(17, 0, 0),
            GracePeriodMinutes = 10,
            RequiredMinutes = 480
        };

        var workDate = new DateOnly(2026, 2, 1);
        var sessions = new List<AttendanceSession>
        {
            new()
            {
                WorkDate = workDate,
                ClockInUtc = new DateTime(2026, 2, 1, 8, 20, 0, DateTimeKind.Utc),
                ClockOutUtc = new DateTime(2026, 2, 1, 16, 20, 0, DateTimeKind.Utc),
                Status = AttendanceSessionStatus.Closed
            }
        };

        var result = AttendanceCalculator.Compute(shift, workDate, sessions, []);

        result.WorkedMinutes.Should().Be(480);
        result.LateMinutes.Should().Be(10);
        result.UndertimeMinutes.Should().Be(0);
        result.OvertimeMinutes.Should().Be(0);
        result.DayStatus.Should().Be(AttendanceDayStatus.Present);
    }

    [Fact]
    public void ResolveWorkDate_ShouldReturnPreviousDay_ForNightShiftAfterMidnight()
    {
        var shift = new Shift
        {
            Name = "Night Shift",
            StartTime = new TimeSpan(22, 0, 0),
            EndTime = new TimeSpan(6, 0, 0),
            GracePeriodMinutes = 10,
            RequiredMinutes = 480
        };

        var timestamp = new DateTime(2026, 2, 8, 1, 30, 0, DateTimeKind.Utc);

        var workDate = AttendanceCalculator.ResolveWorkDate(timestamp, shift);

        workDate.Should().Be(new DateOnly(2026, 2, 7));
    }

    [Fact]
    public void Compute_ShouldReturnIncomplete_WhenOpenSessionExists()
    {
        var shift = new Shift
        {
            Name = "Day Shift",
            StartTime = new TimeSpan(8, 0, 0),
            EndTime = new TimeSpan(17, 0, 0),
            GracePeriodMinutes = 10,
            RequiredMinutes = 480
        };

        var workDate = new DateOnly(2026, 2, 2);
        var sessions = new List<AttendanceSession>
        {
            new()
            {
                WorkDate = workDate,
                ClockInUtc = new DateTime(2026, 2, 2, 8, 0, 0, DateTimeKind.Utc),
                ClockOutUtc = null,
                Status = AttendanceSessionStatus.Open
            }
        };

        var result = AttendanceCalculator.Compute(shift, workDate, sessions, []);

        result.DayStatus.Should().Be(AttendanceDayStatus.Incomplete);
    }
}
