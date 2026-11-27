namespace TutorCrm.UiTests.Infrastructure;

/// <summary>
/// UI tests are black-box: they only know the URL of an already running site.
/// TUTORCRM_BASE_URL  – site address (default http://localhost:5150, the "http" launch profile).
/// TUTORCRM_HEADLESS  – "false" to watch the browser (default true).
/// TUTORCRM_SCREENSHOTS – folder for screenshots (default ./screenshots next to the test binaries).
/// </summary>
public static class UiTestSettings
{
    public static string BaseUrl =>
        (Environment.GetEnvironmentVariable("TUTORCRM_BASE_URL") ?? "http://localhost:5150").TrimEnd('/');

    public static bool Headless =>
        !string.Equals(Environment.GetEnvironmentVariable("TUTORCRM_HEADLESS"), "false", StringComparison.OrdinalIgnoreCase);

    public static string ScreenshotsDirectory =>
        Environment.GetEnvironmentVariable("TUTORCRM_SCREENSHOTS")
        ?? Path.Combine(AppContext.BaseDirectory, "screenshots");

    public static TimeSpan WaitTimeout => TimeSpan.FromSeconds(10);
}
