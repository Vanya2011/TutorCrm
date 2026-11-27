using System.Globalization;
using OpenQA.Selenium;

namespace TutorCrm.UiTests.Pages;

public class LessonFormPage : BasePage
{
    public LessonFormPage(IWebDriver driver) : base(driver) { }

    public LessonFormPage WaitLoaded()
    {
        Find("lesson-form");
        return this;
    }

    public LessonFormPage OpenCreate()
    {
        GoTo("/Lessons/Create");
        return WaitLoaded();
    }

    public LessonFormPage OpenEdit(string id)
    {
        GoTo($"/Lessons/Edit/{id}");
        return WaitLoaded();
    }

    public LessonFormPage Fill(string? studentId, string? subjectId, DateTime start, int duration)
    {
        if (studentId is not null) SelectByValue("StudentId", studentId);
        if (subjectId is not null) SelectByValue("SubjectId", subjectId);
        SetValue("StartTime", start.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture));
        Type("DurationMinutes", duration.ToString(CultureInfo.InvariantCulture));
        return this;
    }

    public LessonFormPage SetStatus(string status)
    {
        SelectByValue("Status", status);
        return this;
    }

    public LessonFormPage SubmitExpectingErrors()
    {
        ClickAndWaitForReload("submit-button");
        return WaitLoaded();
    }

    public LessonDetailsPage SubmitExpectingSuccess()
    {
        ClickAndWaitForReload("submit-button");
        WaitForPath(p => p.StartsWith("/Lessons/Details/", StringComparison.OrdinalIgnoreCase));
        return new LessonDetailsPage(Driver);
    }
}

public class LessonDetailsPage : BasePage
{
    public LessonDetailsPage(IWebDriver driver) : base(driver)
    {
        Find("lesson-status");
        LessonId = CurrentPath.Split('/').Last();
    }

    public string LessonId { get; }

    public string Status => Find("lesson-status").GetAttribute("data-status") ?? string.Empty;

    public decimal Price => ParseValue(Find("lesson-price"));

    public LessonDetailsPage SetStatus(string status)
    {
        ClickAndWaitForReload($"set-status-{status}");
        return new LessonDetailsPage(Driver);
    }

    public StudentDetailsPage OpenStudent()
    {
        Click("lesson-student-link");
        return new StudentDetailsPage(Driver);
    }
}

public class PaymentFormPage : BasePage
{
    public PaymentFormPage(IWebDriver driver) : base(driver) { }

    public PaymentFormPage WaitLoaded()
    {
        Find("payment-form");
        return this;
    }

    public PaymentFormPage OpenCreate(string? studentId = null)
    {
        GoTo(studentId is null ? "/Payments/Create" : $"/Payments/Create?studentId={studentId}");
        return WaitLoaded();
    }

    public PaymentFormPage Fill(string amount, string method = "Cash", string? comment = null)
    {
        Type("Amount", amount);
        SelectByValue("Method", method);
        if (comment is not null) Type("Comment", comment);
        return this;
    }

    public PaymentFormPage SubmitExpectingErrors()
    {
        ClickAndWaitForReload("submit-button");
        return WaitLoaded();
    }

    public StudentDetailsPage SubmitExpectingSuccess()
    {
        ClickAndWaitForReload("submit-button");
        WaitForPath(p => p.StartsWith("/Students/Details/", StringComparison.OrdinalIgnoreCase));
        return new StudentDetailsPage(Driver);
    }
}

public class ReportsPage : BasePage
{
    public ReportsPage(IWebDriver driver) : base(driver) { }

    public ReportsPage OpenDebtors()
    {
        GoTo("/Reports/Debtors");
        Find("page-title");
        return this;
    }

    public IReadOnlyList<string> DebtorNames => FindAll("debtor-name").Select(e => e.Text.Trim()).ToList();

    public ReportsPage OpenIncome(DateTime from, DateTime to)
    {
        GoTo("/Reports/Income");
        SetValue("From", from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        SetValue("To", to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        ClickAndWaitForReload("submit-button");
        Find("income-form");
        return this;
    }

    public bool HasIncomeReport => Exists("income-report");

    public decimal IncomeTotal => ParseValue(Find("income-total"));
}
