using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Enums;

namespace TutorCrm.Application.Rules;

public static class BalanceCalculator
{
    /// <summary>
    /// Charged = completed lessons (+ missed lessons when chargeForMissedLessons is set).
    /// Scheduled and cancelled lessons are free.
    /// </summary>
    public static decimal CalculateCharged(IEnumerable<Lesson> lessons, bool chargeForMissedLessons) =>
        lessons.Where(l => IsCharged(l.Status, chargeForMissedLessons)).Sum(l => l.Price);

    public static decimal CalculatePaid(IEnumerable<Payment> payments) => payments.Sum(p => p.Amount);

    public static decimal CalculateBalance(IEnumerable<Payment> payments, IEnumerable<Lesson> lessons, bool chargeForMissedLessons) =>
        CalculatePaid(payments) - CalculateCharged(lessons, chargeForMissedLessons);

    public static bool IsCharged(LessonStatus status, bool chargeForMissedLessons) =>
        status == LessonStatus.Completed || (status == LessonStatus.Missed && chargeForMissedLessons);
}
