using TutorCrm.UiTests.Infrastructure;
using TutorCrm.UiTests.Pages;

namespace TutorCrm.UiTests.Tests;

public class StudentTests : UiTestBase
{
    // ---------- Positive ----------

    [Fact]
    public void CreateStudent_ValidData_OpensDetailsAndAppearsInList()
    {
        // Arrange
        var name = Unique("Олена Тестова");
        var email = UniqueEmail();

        // Act
        var details = CreateStudent(name, email);

        // Assert
        Assert.Equal(name, details.FullName);
        Assert.Equal(email, details.Email);
        Assert.Contains("додано", details.SuccessMessage);
        Assert.Equal(0m, details.Balance);
        Screenshot("student-created");
        Assert.Contains(name, OpenStudents().StudentNames);
    }

    [Fact]
    public void EditStudent_ChangePhone_ShowsNewPhone()
    {
        var details = CreateStudent();

        var updated = details.Edit().SetPhone("+380679998877").SubmitExpectingSuccess();

        Assert.Equal("+380679998877", updated.Phone);
        Assert.Contains("оновлено", updated.SuccessMessage);
    }

    [Fact]
    public void DeleteStudent_Confirm_RemovesFromList()
    {
        var name = Unique("Видалити");
        var details = CreateStudent(name);
        var id = details.StudentId;

        var list = details.DeleteAndConfirm();
        ForgetStudent(id);

        Assert.Contains("видалено", list.SuccessMessage);
        Assert.DoesNotContain(name, list.StudentNames);
    }

    [Fact]
    public void SearchStudents_ByEmail_FindsOnlyMatchingStudent()
    {
        var name = Unique("Пошук");
        var email = UniqueEmail();
        CreateStudent(name, email);

        var list = OpenStudents().Search(email);

        Assert.Equal([name], list.StudentNames);
    }

    [Fact]
    public void SearchStudents_NoMatches_ShowsEmptyMessage()
    {
        var list = OpenStudents().Search("такого-учня-немає-" + Guid.NewGuid());

        Assert.True(list.IsEmpty);
    }

    // ---------- Negative ----------

    [Fact]
    public void CreateStudent_EmptyRequiredFields_ShowsErrorsForEachField()
    {
        // Arrange
        var form = new StudentFormPage(Driver).OpenCreate();

        // Act
        form.Fill("", "", "").SubmitExpectingErrors();

        // Assert
        Assert.Equal("Вкажіть ПІБ учня.", form.ErrorFor("FullName"));
        Assert.Equal("Вкажіть email.", form.ErrorFor("Email"));
        Assert.Equal("Вкажіть телефон.", form.ErrorFor("Phone"));
        Assert.EndsWith("/Students/Create", form.CurrentPath);
        Screenshot("student-empty-fields");
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("user@")]
    public void CreateStudent_InvalidEmail_ShowsEmailError(string email)
    {
        var form = new StudentFormPage(Driver).OpenCreate();

        form.Fill(Unique("Учень"), email, "+380501234567").SubmitExpectingErrors();

        Assert.Equal("Некоректний формат email.", form.ErrorFor("Email"));
        Assert.Equal(string.Empty, form.ErrorFor("FullName"));
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("phone")]
    public void CreateStudent_InvalidPhone_ShowsPhoneError(string phone)
    {
        var form = new StudentFormPage(Driver).OpenCreate();

        form.Fill(Unique("Учень"), UniqueEmail(), phone).SubmitExpectingErrors();

        Assert.StartsWith("Некоректний формат телефону", form.ErrorFor("Phone"));
    }

    [Fact]
    public void CreateStudent_DuplicateEmail_ShowsEmailError()
    {
        var email = UniqueEmail();
        CreateStudent(email: email);

        var form = new StudentFormPage(Driver).OpenCreate();
        form.Fill(Unique("Двійник"), email.ToUpperInvariant(), "+380501234567").SubmitExpectingErrors();

        Assert.Equal("Учень з таким email вже існує.", form.ErrorFor("Email"));
    }

    [Fact]
    public void CreateStudent_DiscountAbove100_ShowsDiscountError()
    {
        var form = new StudentFormPage(Driver).OpenCreate();

        form.Fill(Unique("Учень"), UniqueEmail(), "+380501234567", discount: 150).SubmitExpectingErrors();

        Assert.Equal("Знижка має бути в межах від 0 до 100 %.", form.ErrorFor("DiscountPercent"));
    }

    [Fact]
    public void CreateStudent_EmptyDiscount_ShowsRequiredError()
    {
        var form = new StudentFormPage(Driver).OpenCreate();

        form.Fill(Unique("Учень"), UniqueEmail(), "+380501234567").SetDiscount("").SubmitExpectingErrors();

        Assert.Equal("Поле обов'язкове.", form.ErrorFor("DiscountPercent"));
    }

    [Fact]
    public void EditStudent_InvalidEmail_KeepsOldValueAndShowsError()
    {
        var details = CreateStudent();
        var originalEmail = details.Email;
        var name = details.FullName;

        var form = details.Edit();
        form.Fill(name, "broken", "+380501234567").SubmitExpectingErrors();

        Assert.Equal("Некоректний формат email.", form.ErrorFor("Email"));
        Assert.Equal(originalEmail, StudentDetailsPage.Open(Driver, details.StudentId).Email);
    }

    [Fact]
    public void StudentDetails_UnknownId_ShowsNotFoundPage()
    {
        Driver.Navigate().GoToUrl($"{UiTestSettings.BaseUrl}/Students/Details/{Guid.NewGuid()}");

        Assert.True(new StudentsPageProbe(Driver).IsNotFoundPage);
    }

    /// <summary>Minimal page object to inspect any page (e.g. the 404 page).</summary>
    private sealed class StudentsPageProbe(OpenQA.Selenium.IWebDriver driver) : BasePage(driver);
}
