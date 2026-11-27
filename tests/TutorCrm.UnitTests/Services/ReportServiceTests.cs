using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TutorCrm.Application.Options;
using TutorCrm.Application.Services;
using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Enums;
using TutorCrm.Domain.Interfaces;
using static TutorCrm.UnitTests.Helpers.TestHelpers;

namespace TutorCrm.UnitTests.Services;

public class ReportServiceTests
{
    private readonly Mock<IStudentRepository> _students = new();
    private readonly Mock<IPaymentRepository> _payments = new();
    private readonly Mock<ILessonRepository> _lessons = new();
    private readonly TutoringOptions _options = DefaultOptions();

    private ReportService CreateService() => new(
        _students.Object, _payments.Object, _lessons.Object, Monitor(_options), NullLogger<ReportService>.Instance);

    /// <summary>Student who paid <paramref name="paid"/> and had lessons with the given status/price pairs.</summary>
    private static Student StudentWith(string name, decimal paid, params (LessonStatus Status, decimal Price)[] lessons)
    {
        var student = Student(name: name);
        if (paid > 0) student.Payments.Add(Payment(paid));
        foreach (var (status, price) in lessons)
            student.Lessons.Add(Lesson(Now, status: status, price: price));
        return student;
    }

    [Fact]
    public async Task GetStudentBalanceAsync_ComputesPaidChargedAndBalance()
    {
        // Arrange
        var student = StudentWith("Олена", 1000,
            (LessonStatus.Completed, 400), (LessonStatus.Missed, 300), (LessonStatus.Cancelled, 500), (LessonStatus.Scheduled, 200));
        _students.Setup(r => r.GetByIdWithFinancesAsync(student.Id)).ReturnsAsync(student);

        // Act
        var balance = await CreateService().GetStudentBalanceAsync(student.Id);

        // Assert
        Assert.NotNull(balance);
        Assert.Equal(1000m, balance.TotalPaid);
        Assert.Equal(700m, balance.TotalCharged);
        Assert.Equal(300m, balance.Balance);
        Assert.Equal(1, balance.CompletedLessons);
        Assert.Equal(1, balance.MissedLessons);
    }

    [Fact]
    public async Task GetStudentBalanceAsync_MissedLessonsFree_WhenOptionDisabled()
    {
        _options.ChargeForMissedLessons = false;
        var student = StudentWith("Олена", 1000, (LessonStatus.Completed, 400), (LessonStatus.Missed, 300));
        _students.Setup(r => r.GetByIdWithFinancesAsync(student.Id)).ReturnsAsync(student);

        var balance = await CreateService().GetStudentBalanceAsync(student.Id);

        Assert.Equal(600m, balance!.Balance);
    }

    [Fact]
    public async Task GetStudentBalanceAsync_UnknownStudent_ReturnsNull()
    {
        Assert.Null(await CreateService().GetStudentBalanceAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetDebtorsAsync_ReturnsOnlyStudentsBelowThreshold_SortedByDebt()
    {
        // Arrange
        _students.Setup(r => r.GetAllWithFinancesAsync()).ReturnsAsync(
        [
            StudentWith("Борг 100", 300, (LessonStatus.Completed, 400)),
            StudentWith("Нуль", 400, (LessonStatus.Completed, 400)),
            StudentWith("Переплата", 500, (LessonStatus.Completed, 400)),
            StudentWith("Борг 800", 0, (LessonStatus.Completed, 400), (LessonStatus.Missed, 400))
        ]);

        // Act
        var debtors = await CreateService().GetDebtorsAsync();

        // Assert
        Assert.Equal(["Борг 800", "Борг 100"], debtors.Select(d => d.FullName));
        Assert.Equal([-800m, -100m], debtors.Select(d => d.Balance));
    }

    [Fact]
    public async Task GetDebtorsAsync_UsesThresholdFromOptions()
    {
        _options.DebtThreshold = -500;
        _students.Setup(r => r.GetAllWithFinancesAsync()).ReturnsAsync(
        [
            StudentWith("Борг 100", 300, (LessonStatus.Completed, 400)),
            StudentWith("Борг 800", 0, (LessonStatus.Completed, 800))
        ]);

        var debtors = await CreateService().GetDebtorsAsync();

        Assert.Equal("Борг 800", Assert.Single(debtors).FullName);
    }

    [Fact]
    public async Task GetDebtorsAsync_BalanceEqualToThreshold_IsNotDebtor()
    {
        _students.Setup(r => r.GetAllWithFinancesAsync()).ReturnsAsync([StudentWith("Нуль", 400, (LessonStatus.Completed, 400))]);

        Assert.Empty(await CreateService().GetDebtorsAsync());
    }

    [Fact]
    public async Task GetIncomeReportAsync_SumsPaymentsAndCompletedLessons()
    {
        // Arrange
        var from = new DateTime(2026, 11, 1);
        var to = new DateTime(2026, 11, 30);
        _payments.Setup(r => r.GetBetweenAsync(from, to.AddDays(1))).ReturnsAsync(
        [
            Payment(500, from, PaymentMethod.Cash),
            Payment(300, from, PaymentMethod.Cash),
            Payment(1000, to, PaymentMethod.Card)
        ]);
        _lessons.Setup(r => r.GetStartingBetweenAsync(from, to.AddDays(1))).ReturnsAsync(
        [
            Lesson(from.AddHours(10), status: LessonStatus.Completed, price: 400),
            Lesson(from.AddHours(12), status: LessonStatus.Completed, price: 450),
            Lesson(from.AddHours(14), status: LessonStatus.Cancelled, price: 400),
            Lesson(from.AddHours(16), status: LessonStatus.Missed, price: 400)
        ]);

        // Act
        var report = await CreateService().GetIncomeReportAsync(from, to);

        // Assert
        Assert.Equal(1800m, report.TotalPayments);
        Assert.Equal(3, report.PaymentsCount);
        Assert.Equal(800m, report.PaymentsByMethod[PaymentMethod.Cash]);
        Assert.Equal(1000m, report.PaymentsByMethod[PaymentMethod.Card]);
        Assert.False(report.PaymentsByMethod.ContainsKey(PaymentMethod.Transfer));
        Assert.Equal(2, report.CompletedLessonsCount);
        Assert.Equal(850m, report.CompletedLessonsAmount);
    }

    [Fact]
    public async Task GetIncomeReportAsync_IncludesWholeLastDay()
    {
        // The upper bound must be the start of the next day, so payments made late on the last day are included.
        var day = new DateTime(2026, 11, 15, 18, 45, 0);
        _payments.Setup(r => r.GetBetweenAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())).ReturnsAsync([]);
        _lessons.Setup(r => r.GetStartingBetweenAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())).ReturnsAsync([]);

        await CreateService().GetIncomeReportAsync(day, day);

        _payments.Verify(r => r.GetBetweenAsync(new DateTime(2026, 11, 15), new DateTime(2026, 11, 16)), Times.Once);
    }

    [Fact]
    public async Task GetIncomeReportAsync_FromAfterTo_Throws()
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            CreateService().GetIncomeReportAsync(new DateTime(2026, 12, 2), new DateTime(2026, 12, 1)));

        Assert.Equal(ReportService.InvalidPeriodMessage, Assert.Single(ex.Errors).ErrorMessage);
        _payments.Verify(r => r.GetBetweenAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public async Task GetIncomeReportAsync_EmptyPeriod_ReturnsZeros()
    {
        _payments.Setup(r => r.GetBetweenAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())).ReturnsAsync([]);
        _lessons.Setup(r => r.GetStartingBetweenAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())).ReturnsAsync([]);

        var report = await CreateService().GetIncomeReportAsync(Now, Now);

        Assert.Equal(0m, report.TotalPayments);
        Assert.Equal(0, report.CompletedLessonsCount);
        Assert.Empty(report.PaymentsByMethod);
    }
}
