using TutorCrm.Application.Rules;
using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Enums;
using static TutorCrm.UnitTests.Helpers.TestHelpers;

namespace TutorCrm.UnitTests.Rules;

public class BalanceCalculatorTests
{
    private static List<Lesson> MixedLessons() =>
    [
        Lesson(Now, status: LessonStatus.Completed, price: 400),
        Lesson(Now, status: LessonStatus.Completed, price: 600),
        Lesson(Now, status: LessonStatus.Missed, price: 300),
        Lesson(Now, status: LessonStatus.Cancelled, price: 500),
        Lesson(Now, status: LessonStatus.Scheduled, price: 200)
    ];

    [Fact]
    public void CalculateCharged_ChargeForMissed_CountsCompletedAndMissed()
    {
        var charged = BalanceCalculator.CalculateCharged(MixedLessons(), chargeForMissedLessons: true);

        Assert.Equal(1300m, charged);
    }

    [Fact]
    public void CalculateCharged_DoNotChargeForMissed_CountsCompletedOnly()
    {
        var charged = BalanceCalculator.CalculateCharged(MixedLessons(), chargeForMissedLessons: false);

        Assert.Equal(1000m, charged);
    }

    [Fact]
    public void CalculateBalance_PaymentsMinusCharged()
    {
        // Arrange
        var payments = new List<Payment> { Payment(1000), Payment(500) };

        // Act
        var balance = BalanceCalculator.CalculateBalance(payments, MixedLessons(), chargeForMissedLessons: true);

        // Assert
        Assert.Equal(200m, balance);
    }

    [Fact]
    public void CalculateBalance_NoPaymentsNoLessons_IsZero()
    {
        Assert.Equal(0m, BalanceCalculator.CalculateBalance([], [], true));
    }

    [Fact]
    public void CalculateBalance_OnlyCompletedLessons_IsNegative()
    {
        var lessons = new List<Lesson> { Lesson(Now, status: LessonStatus.Completed, price: 450) };

        Assert.Equal(-450m, BalanceCalculator.CalculateBalance([], lessons, true));
    }

    [Theory]
    [InlineData(LessonStatus.Completed, true, true)]
    [InlineData(LessonStatus.Completed, false, true)]
    [InlineData(LessonStatus.Missed, true, true)]
    [InlineData(LessonStatus.Missed, false, false)]
    [InlineData(LessonStatus.Cancelled, true, false)]
    [InlineData(LessonStatus.Scheduled, true, false)]
    public void IsCharged_DependsOnStatusAndOption(LessonStatus status, bool chargeMissed, bool expected)
    {
        Assert.Equal(expected, BalanceCalculator.IsCharged(status, chargeMissed));
    }
}
