namespace Marcel.Application.Rules;

public static class LeaveRules
{
    public static bool Overlaps(DateOnly startA, DateOnly endA, DateOnly startB, DateOnly endB)
        => startA <= endB && startB <= endA;

    public static decimal ComputeRequestedDays(DateOnly dateFrom, DateOnly dateTo, bool isHalfDay)
    {
        if (isHalfDay)
        {
            return 0.5m;
        }

        var days = dateTo.DayNumber - dateFrom.DayNumber + 1;
        return Math.Max(0, days);
    }
}
