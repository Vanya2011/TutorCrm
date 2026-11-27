using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using TutorCrm.UiTests.Pages;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace TutorCrm.UiTests.Infrastructure;

/// <summary>
/// Base class for UI tests: a fresh Chrome per test (xUnit creates a new instance per test),
/// unique test data helpers and clean-up of everything the test created.
/// Selenium Manager downloads a matching chromedriver automatically.
/// </summary>
public abstract class UiTestBase : IDisposable
{
    private static readonly Random Random = new();
    private readonly List<string> _createdStudentIds = [];
    private readonly List<string> _createdSubjectIds = [];

    protected UiTestBase()
    {
        var options = new ChromeOptions();
        if (UiTestSettings.Headless) options.AddArgument("--headless=new");
        options.AddArgument("--window-size=1400,1000");
        options.AddArgument("--lang=uk");
        options.AddArgument("--no-sandbox");
        options.AddArgument("--disable-dev-shm-usage");

        Driver = new ChromeDriver(options);
        Driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(30);
    }

    protected IWebDriver Driver { get; }

    protected static string Unique(string prefix) => $"{prefix} {Guid.NewGuid().ToString("N")[..8]}";

    protected static string UniqueEmail() => $"ui.{Guid.NewGuid():N}@example.com";

    /// <summary>
    /// A random future slot, far enough from "now" and from other test runs to avoid accidental overlaps.
    /// </summary>
    protected static DateTime FreeSlot()
    {
        lock (Random)
        {
            var day = DateTime.Today.AddYears(2).AddDays(Random.Next(0, 3000));
            return day.AddHours(Random.Next(8, 18));
        }
    }

    protected StudentsPage OpenStudents() => new StudentsPage(Driver).Open();

    /// <summary>Creates a student through the UI and returns the opened details page.</summary>
    protected StudentDetailsPage CreateStudent(string? name = null, string? email = null, decimal discount = 0)
    {
        var details = new StudentFormPage(Driver).OpenCreate()
            .Fill(name ?? Unique("Учень"), email ?? UniqueEmail(), "+380501234567", discount: discount)
            .SubmitExpectingSuccess();
        TrackStudent(details.StudentId);
        return details;
    }

    /// <summary>Creates a subject through the UI and returns its id.</summary>
    protected string CreateSubject(decimal rate, string? name = null)
    {
        name ??= Unique("Предмет");
        var subjects = new SubjectFormPage(Driver).OpenCreate().Fill(name, rate).SubmitExpectingSuccess();
        var id = subjects.IdOf(name);
        _createdSubjectIds.Add(id);
        return id;
    }

    protected void TrackStudent(string id) => _createdStudentIds.Add(id);

    protected void ForgetStudent(string id) => _createdStudentIds.Remove(id);

    protected void ForgetSubject(string id) => _createdSubjectIds.Remove(id);

    protected void Screenshot(string name)
    {
        Directory.CreateDirectory(UiTestSettings.ScreenshotsDirectory);
        var file = Path.Combine(UiTestSettings.ScreenshotsDirectory, $"{name}.png");
        ((ITakesScreenshot)Driver).GetScreenshot().SaveAsFile(file);
    }

    public void Dispose()
    {
        try
        {
            // Students first: deleting a student cascades to lessons, after that subjects can be removed.
            foreach (var id in _createdStudentIds) DeleteVia($"/Students/Delete/{id}");
            foreach (var id in _createdSubjectIds) DeleteVia($"/Subjects/Delete/{id}");
        }
        finally
        {
            Driver.Quit();
            GC.SuppressFinalize(this);
        }
    }

    private void DeleteVia(string path)
    {
        try
        {
            Driver.Navigate().GoToUrl(UiTestSettings.BaseUrl + path);
            var buttons = Driver.FindElements(By.CssSelector("[data-testid='confirm-delete']"));
            if (buttons.Count == 0) return;

            buttons[0].Click();
            // Wait for the POST/redirect to finish, otherwise the next navigation or Quit() can abort it.
            new OpenQA.Selenium.Support.UI.WebDriverWait(Driver, UiTestSettings.WaitTimeout)
                .Until(d => !new Uri(d.Url).AbsolutePath.Contains("/Delete/", StringComparison.OrdinalIgnoreCase));
        }
        catch (WebDriverException)
        {
            // Clean-up is best effort; never hide the real test result.
        }
    }
}
