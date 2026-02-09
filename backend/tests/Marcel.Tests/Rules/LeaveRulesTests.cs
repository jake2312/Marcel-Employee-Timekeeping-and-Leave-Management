using FluentAssertions;
using Marcel.Application.Rules;

namespace Marcel.Tests.Rules;

public class LeaveRulesTests
{
    [Theory]
    [InlineData("2026-02-01", "2026-02-03", "2026-02-03", "2026-02-05", true)]
    [InlineData("2026-02-01", "2026-02-02", "2026-02-03", "2026-02-05", false)]
    public void Overlaps_ShouldReturnExpectedResult(string startA, string endA, string startB, string endB, bool expected)
    {
        var result = LeaveRules.Overlaps(
            DateOnly.Parse(startA),
            DateOnly.Parse(endA),
            DateOnly.Parse(startB),
            DateOnly.Parse(endB));

        result.Should().Be(expected);
    }

    [Fact]
    public void ComputeRequestedDays_ShouldReturnInclusiveDayCount()
    {
        var result = LeaveRules.ComputeRequestedDays(new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 3), false);

        result.Should().Be(3);
    }

    [Fact]
    public void ComputeRequestedDays_ShouldReturnHalfDay_WhenIsHalfDay()
    {
        var result = LeaveRules.ComputeRequestedDays(new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 1), true);

        result.Should().Be(0.5m);
    }
}
