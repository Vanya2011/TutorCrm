using TutorCrm.UiTests.Infrastructure;
using TutorCrm.UiTests.Pages;

namespace TutorCrm.UiTests.Tests;

public class SubjectTests : UiTestBase
{
    [Fact]
    public void CreateSubject_ValidData_AppearsInListWithRate()
    {
        var name = Unique("Хімія");

        CreateSubject(350.5m, name);

        var subjects = SubjectsPage.Open(Driver);
        Assert.True(subjects.Contains(name));
        Assert.Equal(350.5m, subjects.RateOf(name));
    }

    [Fact]
    public void EditSubject_ChangeRate_UpdatesList()
    {
        var name = Unique("Біологія");
        var id = CreateSubject(300, name);

        var subjects = new SubjectFormPage(Driver).OpenEdit(id).SetRate("420").SubmitExpectingSuccess();

        Assert.Equal(420m, subjects.RateOf(name));
    }

    [Fact]
    public void DeleteSubject_WithoutLessons_RemovesIt()
    {
        var name = Unique("Географія");
        var id = CreateSubject(250, name);

        var subjects = SubjectsPage.Open(Driver).DeleteAndConfirm(id);
        ForgetSubject(id);

        Assert.False(subjects.Contains(name));
    }

    [Fact]
    public void CreateSubject_EmptyName_ShowsError()
    {
        var form = new SubjectFormPage(Driver).OpenCreate();

        form.Fill("", 300).SubmitExpectingErrors();

        Assert.Equal("Вкажіть назву предмета.", form.ErrorFor("Name"));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-50")]
    public void CreateSubject_NonPositiveRate_ShowsError(string rate)
    {
        var form = new SubjectFormPage(Driver).OpenCreate();

        form.Fill(Unique("Предмет"), 1).SetRate(rate).SubmitExpectingErrors();

        Assert.Equal("Ставка за годину має бути більшою за 0.", form.ErrorFor("HourlyRate"));
    }

    [Fact]
    public void CreateSubject_DuplicateName_ShowsError()
    {
        var name = Unique("Астрономія");
        CreateSubject(300, name);

        var form = new SubjectFormPage(Driver).OpenCreate();
        form.Fill(name, 300).SubmitExpectingErrors();

        Assert.Equal("Предмет з такою назвою вже існує.", form.ErrorFor("Name"));
    }

    [Fact]
    public void DeleteSubject_WithLessons_ShowsErrorAndKeepsSubject()
    {
        // Arrange
        var name = Unique("Інформатика");
        var subjectId = CreateSubject(400, name);
        var student = CreateStudent();
        student.AddLesson().Fill(null, subjectId, FreeSlot(), 60).SubmitExpectingSuccess();

        // Act
        var subjects = SubjectsPage.Open(Driver).DeleteAndConfirm(subjectId);

        // Assert
        Assert.Equal("Неможливо видалити предмет, за яким є заняття.", subjects.ErrorMessage);
        Assert.True(subjects.Contains(name));
        Screenshot("subject-delete-with-lessons");
    }
}
