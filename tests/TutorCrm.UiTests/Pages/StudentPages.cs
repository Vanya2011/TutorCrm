using OpenQA.Selenium;

namespace TutorCrm.UiTests.Pages;

public class StudentsPage : BasePage
{
    public StudentsPage(IWebDriver driver) : base(driver) { }

    public StudentsPage Open()
    {
        GoTo("/Students");
        Find("page-title");
        return this;
    }

    public StudentsPage Search(string text)
    {
        Type("search-input", text);
        ClickAndWaitForReload("search-button");
        Find("page-title");
        return this;
    }

    public IReadOnlyList<string> StudentNames =>
        FindAll("student-name").Select(e => e.Text.Trim()).ToList();

    public bool Contains(string name) => StudentNames.Contains(name);

    public bool IsEmpty => Exists("students-empty");
}

public class StudentFormPage : BasePage
{
    public StudentFormPage(IWebDriver driver) : base(driver) { }

    public StudentFormPage OpenCreate()
    {
        GoTo("/Students/Create");
        Find("student-form");
        return this;
    }

    public StudentFormPage OpenEdit(string id)
    {
        GoTo($"/Students/Edit/{id}");
        Find("student-form");
        return this;
    }

    public StudentFormPage Fill(string fullName, string email, string phone, string? grade = null, decimal? discount = null)
    {
        Type("FullName", fullName);
        Type("Email", email);
        Type("Phone", phone);
        if (grade is not null) Type("Grade", grade);
        if (discount is not null) Type("DiscountPercent", FormatDecimal(discount.Value));
        return this;
    }

    public StudentFormPage SetPhone(string phone)
    {
        Type("Phone", phone);
        return this;
    }

    public StudentFormPage SetDiscount(string value)
    {
        Type("DiscountPercent", value);
        return this;
    }

    /// <summary>Submits and expects the form to come back with validation errors.</summary>
    public StudentFormPage SubmitExpectingErrors()
    {
        ClickAndWaitForReload("submit-button");
        Find("student-form");
        return this;
    }

    public StudentDetailsPage SubmitExpectingSuccess()
    {
        ClickAndWaitForReload("submit-button");
        WaitForPath(p => p.StartsWith("/Students/Details/", StringComparison.OrdinalIgnoreCase));
        return new StudentDetailsPage(Driver);
    }
}

public class StudentDetailsPage : BasePage
{
    public StudentDetailsPage(IWebDriver driver) : base(driver)
    {
        Find("student-full-name");
        // Captured once: the browser may later navigate away while the test still needs the id.
        StudentId = CurrentPath.Split('/').Last();
    }

    public static StudentDetailsPage Open(IWebDriver driver, string id)
    {
        driver.Navigate().GoToUrl($"{Infrastructure.UiTestSettings.BaseUrl}/Students/Details/{id}");
        return new StudentDetailsPage(driver);
    }

    public string StudentId { get; }

    public string FullName => Find("student-full-name").Text.Trim();
    public string Email => Find("student-email").Text.Trim();
    public string Phone => Find("student-phone").Text.Trim();

    public decimal Balance => ParseValue(Find("student-balance"));
    public decimal TotalPaid => ParseValue(Find("student-total-paid"));
    public decimal TotalCharged => ParseValue(Find("student-total-charged"));

    public int LessonsCount => FindAll("student-lesson-row").Count;
    public int PaymentsCount => FindAll("student-payment-row").Count;

    public IReadOnlyList<string> LessonStatuses =>
        FindAll("lesson-status").Select(e => e.GetAttribute("data-status") ?? string.Empty).ToList();

    public decimal FirstLessonPrice => ParseValue(FindAll("lesson-price").First());

    public StudentDetailsPage CompleteFirstLesson()
    {
        ClickAndWaitForReload("lesson-complete");
        return new StudentDetailsPage(Driver);
    }

    public LessonFormPage AddLesson()
    {
        Click("add-lesson");
        return new LessonFormPage(Driver).WaitLoaded();
    }

    public PaymentFormPage AddPayment()
    {
        Click("add-payment");
        return new PaymentFormPage(Driver).WaitLoaded();
    }

    public StudentFormPage Edit()
    {
        Click("edit-student");
        return new StudentFormPage(Driver);
    }

    public StudentsPage DeleteAndConfirm()
    {
        Click("delete-student");
        ClickAndWaitForReload("confirm-delete");
        WaitForPath(p => p.TrimEnd('/').Equals("/Students", StringComparison.OrdinalIgnoreCase));
        return new StudentsPage(Driver);
    }
}
