using FluentAssertions;
using Marcel.Application.Rules;
using Marcel.Domain.Entities;

namespace Marcel.Tests.Rules;

public class ClockSessionRulesTests
{
    [Fact]
    public void CanClockIn_ShouldReturnFalse_WhenOpenSessionExists()
    {
        var sessions = new List<AttendanceSession>
        {
            new() { ClockOutUtc = null }
        };

        ClockSessionRules.CanClockIn(sessions).Should().BeFalse();
    }

    [Fact]
    public void CanClockOut_ShouldReturnTrue_WhenOpenSessionExists()
    {
        var sessions = new List<AttendanceSession>
        {
            new() { ClockOutUtc = null }
        };

        ClockSessionRules.CanClockOut(sessions).Should().BeTrue();
    }

    [Fact]
    public void CanClockIn_ShouldReturnTrue_WhenAllSessionsClosed()
    {
        var sessions = new List<AttendanceSession>
        {
            new() { ClockOutUtc = DateTime.UtcNow }
        };

        ClockSessionRules.CanClockIn(sessions).Should().BeTrue();
    }
}
