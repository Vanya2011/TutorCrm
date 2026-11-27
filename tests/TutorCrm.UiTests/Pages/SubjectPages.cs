using OpenQA.Selenium;

namespace TutorCrm.UiTests.Pages;

public class SubjectsPage : BasePage
{
    public SubjectsPage(IWebDriver driver) : base(driver)
    {
        Find("page-title");
    }

    public static SubjectsPage Open(IWebDriver driver)
    {
        driver.Navigate().GoToUrl($"{Infrastructure.UiTestSettings.BaseUrl}/Subjects");
        return new SubjectsPage(driver);
    }

    private IWebElement? RowOf(string name) =>
        FindAll("subject-row").FirstOrDefault(r => r.FindElement(TestId("subject-name")).Text.Trim() == name);

    public bool Contains(string name) => RowOf(name) is not null;

    public string IdOf(string name) =>
        RowOf(name)?.GetAttribute("data-id") ?? throw new InvalidOperationException($"Subject '{name}' not found.");

    public decimal RateOf(string name) => ParseValue(RowOf(name)!.FindElement(TestId("subject-rate")));

    public SubjectsPage DeleteAndConfirm(string id)
    {
        GoTo($"/Subjects/Delete/{id}");
        ClickAndWaitForReload("confirm-delete");
        WaitForPath(p => p.TrimEnd('/').Equals("/Subjects", StringComparison.OrdinalIgnoreCase));
        return new SubjectsPage(Driver);
    }
}

public class SubjectFormPage : BasePage
{
    public SubjectFormPage(IWebDriver driver) : base(driver) { }

    public SubjectFormPage OpenCreate()
    {
        GoTo("/Subjects/Create");
        Find("subject-form");
        return this;
    }

    public SubjectFormPage OpenEdit(string id)
    {
        GoTo($"/Subjects/Edit/{id}");
        Find("subject-form");
        return this;
    }

    public SubjectFormPage Fill(string name, decimal rate, string? description = null)
    {
        Type("Name", name);
        SetRate(FormatDecimal(rate));
        if (description is not null) Type("Description", description);
        return this;
    }

    public SubjectFormPage SetRate(string rate)
    {
        Type("HourlyRate", rate);
        return this;
    }

    public SubjectFormPage SubmitExpectingErrors()
    {
        ClickAndWaitForReload("submit-button");
        Find("subject-form");
        return this;
    }

    public SubjectsPage SubmitExpectingSuccess()
    {
        ClickAndWaitForReload("submit-button");
        WaitForPath(p => p.TrimEnd('/').Equals("/Subjects", StringComparison.OrdinalIgnoreCase));
        return new SubjectsPage(Driver);
    }
}
