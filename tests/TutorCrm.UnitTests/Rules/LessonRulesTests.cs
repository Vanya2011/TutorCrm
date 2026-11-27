using TutorCrm.Application.Rules;

namespace TutorCrm.UnitTests.Rules;

public class LessonRulesTests
{
    private static readonly DateTime Base = new(2026, 12, 10, 10, 0, 0);

    // Existing lesson: 10:00–11:00. The second lesson starts at Base + offsetMinutes and lasts durationB minutes.
    [Theory]
    [InlineData(0, 60, true)]     // identical interval
    [InlineData(0, 30, true)]     // same start, shorter
    [InlineData(0, 120, true)]    // same start, longer
    [InlineData(15, 30, true)]    // nested inside the existing lesson
    [InlineData(-30, 120, true)]  // existing lesson nested inside the new one
    [InlineData(30, 60, true)]    // starts in the middle, ends later
    [InlineData(-30, 60, true)]   // starts earlier, ends in the middle
    [InlineData(59, 30, true)]    // overlaps by one minute at the end
    [InlineData(-29, 30, true)]   // overlaps by one minute at the start
    [InlineData(60, 60, false)]   // touches: starts exactly when the existing one ends
    [InlineData(-60, 60, false)]  // touches: ends exactly when the existing one starts
    [InlineData(90, 30, false)]   // completely after
    [InlineData(-120, 30, false)] // completely before
    public void Overlaps_ReturnsExpectedResult(int offsetMinutes, int durationB, bool expected)
    {
        // Arrange
        var startB = Base.AddMinutes(offsetMinutes);

        // Act
        var result = LessonRules.Overlaps(Base, 60, startB, durationB);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(0, 60)]
    [InlineData(30, 60)]
    [InlineData(60, 60)]
    [InlineData(-60, 60)]
    public void Overlaps_IsSymmetric(int offsetMinutes, int durationB)
    {
        var startB = Base.AddMinutes(offsetMinutes);

        Assert.Equal(
            LessonRules.Overlaps(Base, 60, startB, durationB),
            LessonRules.Overlaps(startB, durationB, Base, 60));
    }

    [Fact]
    public void Overlaps_LessonsOnDifferentDaysAtSameTime_DoNotOverlap()
    {
        Assert.False(LessonRules.Overlaps(Base, 60, Base.AddDays(1), 60));
    }

    [Fact]
    public void Overlaps_LessonCrossingMidnight_OverlapsWithNextDayMorningLesson()
    {
        var lateEvening = new DateTime(2026, 12, 10, 23, 30, 0);
        var justAfterMidnight = new DateTime(2026, 12, 11, 0, 15, 0);

        Assert.True(LessonRules.Overlaps(lateEvening, 60, justAfterMidnight, 30));
    }

    [Theory]
    [InlineData(400, 60, 0, 400)]
    [InlineData(400, 90, 0, 600)]
    [InlineData(400, 30, 0, 200)]
    [InlineData(450, 60, 10, 405)]
    [InlineData(400, 90, 10, 540)]
    [InlineData(350, 45, 15, 223.13)]   // 350 * 0.75 * 0.85 = 223.125 -> rounded away from zero
    [InlineData(333.33, 60, 0, 333.33)]
    [InlineData(500, 120, 100, 0)]      // 100 % discount -> free
    [InlineData(0, 60, 0, 0)]
    public void CalculatePrice_ReturnsRateTimesHoursMinusDiscount(decimal rate, int minutes, decimal discount, decimal expected)
    {
        // Act
        var price = LessonRules.CalculatePrice(rate, minutes, discount);

        // Assert
        Assert.Equal(expected, price);
    }

    [Theory]
    [InlineData(-1, 60, 0)]
    [InlineData(400, -10, 0)]
    [InlineData(400, 60, -5)]
    [InlineData(400, 60, 100.01)]
    public void CalculatePrice_InvalidArguments_Throws(decimal rate, int minutes, decimal discount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LessonRules.CalculatePrice(rate, minutes, discount));
    }
}
