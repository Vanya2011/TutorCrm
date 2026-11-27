using TutorCrm.UiTests.Infrastructure;
using TutorCrm.UiTests.Pages;

namespace TutorCrm.UiTests.Tests;

public class PaymentAndReportTests : UiTestBase
{
    [Fact]
    public void AddPayment_Valid_IncreasesBalance()
    {
        var student = CreateStudent();

        student = student.AddPayment().Fill("1250.50", "Transfer").SubmitExpectingSuccess();

        Assert.Equal(1250.50m, student.Balance);
        Assert.Contains("Оплату додано", student.SuccessMessage);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-100")]
    public void AddPayment_NonPositiveAmount_ShowsError(string amount)
    {
        var student = CreateStudent();

        var form = student.AddPayment().Fill(amount).SubmitExpectingErrors();

        Assert.Equal("Сума оплати має бути більшою за 0.", form.ErrorFor("Amount"));
        Screenshot($"payment-amount-{amount}");
    }

    [Fact]
    public void AddPayment_EmptyAmount_ShowsRequiredError()
    {
        var student = CreateStudent();

        var form = student.AddPayment().Fill("").SubmitExpectingErrors();

        Assert.Equal("Поле обов'язкове.", form.ErrorFor("Amount"));
    }

    [Fact]
    public void AddPayment_NoStudentSelected_ShowsError()
    {
        var form = new PaymentFormPage(Driver).OpenCreate().Fill("500").SubmitExpectingErrors();

        Assert.NotEqual(string.Empty, form.ErrorFor("StudentId"));
    }

    [Fact]
    public void IncomeReport_IncludesNewPayment()
    {
        var student = CreateStudent();
        var before = new ReportsPage(Driver).OpenIncome(DateTime.Today, DateTime.Today).IncomeTotal;

        new PaymentFormPage(Driver).OpenCreate(student.StudentId).Fill("777").SubmitExpectingSuccess();
        var after = new ReportsPage(Driver).OpenIncome(DateTime.Today, DateTime.Today).IncomeTotal;

        Assert.Equal(before + 777m, after);
    }

    [Fact]
    public void IncomeReport_FromAfterTo_ShowsError()
    {
        var report = new ReportsPage(Driver).OpenIncome(DateTime.Today, DateTime.Today.AddDays(-5));

        Assert.False(report.HasIncomeReport);
        Assert.Equal("Дата початку періоду не може бути пізнішою за дату кінця.", report.ErrorFor("From"));
    }
}
