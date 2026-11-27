namespace TutorCrm.Application.Rules;

public static class LessonRules
{
    /// <summary>
    /// Two half-open intervals [startA, endA) and [startB, endB) overlap when each one starts before the other ends.
    /// Lessons that only touch at a boundary (one ends exactly when the next starts) do not overlap.
    /// </summary>
    public static bool Overlaps(DateTime startA, int durationA, DateTime startB, int durationB)
    {
        var endA = startA.AddMinutes(durationA);
        var endB = startB.AddMinutes(durationB);
        return startA < endB && startB < endA;
    }

    /// <summary>Price = hourly rate * hours * (1 - discount / 100), rounded to 2 decimals.</summary>
    public static decimal CalculatePrice(decimal hourlyRate, int durationMinutes, decimal discountPercent)
    {
        if (hourlyRate < 0) throw new ArgumentOutOfRangeException(nameof(hourlyRate));
        if (durationMinutes < 0) throw new ArgumentOutOfRangeException(nameof(durationMinutes));
        if (discountPercent is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(discountPercent));

        var price = hourlyRate * durationMinutes / 60m * (1m - discountPercent / 100m);
        return Math.Round(price, 2, MidpointRounding.AwayFromZero);
    }
}
