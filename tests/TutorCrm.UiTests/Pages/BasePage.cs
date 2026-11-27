using System.Globalization;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using TutorCrm.UiTests.Infrastructure;

namespace TutorCrm.UiTests.Pages;

/// <summary>Common Page Object helpers. Elements are located by stable data-testid attributes.</summary>
public abstract class BasePage
{
    protected BasePage(IWebDriver driver) => Driver = driver;

    protected IWebDriver Driver { get; }

    public string CurrentPath => new Uri(Driver.Url).AbsolutePath;

    protected void GoTo(string path) => Driver.Navigate().GoToUrl(UiTestSettings.BaseUrl + path);

    protected static By TestId(string id) => By.CssSelector($"[data-testid='{id}']");

    protected IWebElement Find(string testId) => Wait().Until(d => d.FindElement(TestId(testId)));

    protected IReadOnlyCollection<IWebElement> FindAll(string testId) => Driver.FindElements(TestId(testId));

    protected bool Exists(string testId) => Driver.FindElements(TestId(testId)).Count > 0;

    protected WebDriverWait Wait()
    {
        var wait = new WebDriverWait(Driver, UiTestSettings.WaitTimeout);
        wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
        return wait;
    }

    protected void Type(string testId, string? value)
    {
        var input = Find(testId);
        input.Clear();
        if (!string.IsNullOrEmpty(value)) input.SendKeys(value);
    }

    /// <summary>Sets an input value through JavaScript (reliable for date/datetime-local/number inputs).</summary>
    protected void SetValue(string testId, string value)
    {
        var input = Find(testId);
        ((IJavaScriptExecutor)Driver).ExecuteScript(
            "arguments[0].value = arguments[1]; arguments[0].dispatchEvent(new Event('change'));", input, value);
    }

    protected void SelectByValue(string testId, string value) => new SelectElement(Find(testId)).SelectByValue(value);

    protected void Click(string testId) => Find(testId).Click();

    /// <summary>Clicks an element that triggers a page load and waits until the old document is gone.</summary>
    protected void ClickAndWaitForReload(string testId)
    {
        var oldDocument = Driver.FindElement(By.TagName("html"));
        Find(testId).Click();
        Wait().Until(driver =>
        {
            try
            {
                var stillAttached = oldDocument.Enabled;
                return !stillAttached && false;
            }
            catch (StaleElementReferenceException)
            {
                return true;
            }
        });
    }

    protected void WaitForPath(Func<string, bool> predicate) => Wait().Until(_ => predicate(CurrentPath));

    public string PageTitle => Find("page-title").Text;

    /// <summary>Text of the validation message rendered next to a form field (empty when the field is valid).</summary>
    public string ErrorFor(string field) => Driver.FindElements(TestId($"{field}-error")).FirstOrDefault()?.Text.Trim() ?? string.Empty;

    public string ValidationSummary => Driver.FindElements(TestId("validation-summary")).FirstOrDefault()?.Text.Trim() ?? string.Empty;

    public string SuccessMessage => Driver.FindElements(TestId("alert-success")).FirstOrDefault()?.Text.Trim() ?? string.Empty;

    public string ErrorMessage => Driver.FindElements(TestId("alert-error")).FirstOrDefault()?.Text.Trim() ?? string.Empty;

    public bool IsNotFoundPage => Exists("not-found");

    protected static decimal ParseValue(IWebElement element) =>
        decimal.Parse(element.GetAttribute("data-value") ?? "0", CultureInfo.InvariantCulture);

    protected static string FormatDecimal(decimal value) => value.ToString(CultureInfo.InvariantCulture);
}
