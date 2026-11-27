using TutorCrm.UiTests.Infrastructure;
using TutorCrm.UiTests.Pages;

namespace TutorCrm.UiTests.Tests;

public class LessonTests : UiTestBase
{
    // ---------- Positive ----------

    [Fact]
    public void ScheduleLesson_PriceIncludesStudentDiscount()
    {
        // Arrange: rate 400/h, 90 min, discount 10 % -> 540
        var subjectId = CreateSubject(400);
        var student = CreateStudent(discount: 10);

        // Act
        var lesson = student.AddLesson().Fill(null, subjectId, FreeSlot(), 90).SubmitExpectingSuccess();

        // Assert
        Assert.Equal("Scheduled", lesson.Status);
        Assert.Equal(540m, lesson.Price);
        Assert.Contains("заплановано", lesson.SuccessMessage);
    }

    [Fact]
    public void FullFlow_ScheduleCompletePay_BalanceUpdates()
    {
        // Arrange
        var subjectId = CreateSubject(500);
        var student = CreateStudent(Unique("Повний сценарій"));
        var studentId = student.StudentId;

        // Act 1: schedule a 60-minute lesson (500 грн)
        var lesson = student.AddLesson().Fill(null, subjectId, FreeSlot(), 60).SubmitExpectingSuccess();
        student = lesson.OpenStudent();
        Assert.Equal(1, student.LessonsCount);
        Assert.Equal(0m, student.Balance); // scheduled lessons are not charged yet

        // Act 2: mark the lesson completed
        student = student.CompleteFirstLesson();
        Assert.Equal(["Completed"], student.LessonStatuses);
        Assert.Equal(-500m, student.Balance);
        Assert.Contains(student.FullName, new ReportsPage(Driver).OpenDebtors().DebtorNames);

        // Act 3: add a payment of 800 грн
        student = StudentDetailsPage.Open(Driver, studentId).AddPayment().Fill("800", "Card", "UI-тест").SubmitExpectingSuccess();

        // Assert
        Assert.Equal(800m, student.TotalPaid);
        Assert.Equal(500m, student.TotalCharged);
        Assert.Equal(300m, student.Balance);
        Assert.Equal(1, student.PaymentsCount);
        Screenshot("full-flow-balance");
        Assert.DoesNotContain(student.FullName, new ReportsPage(Driver).OpenDebtors().DebtorNames);
    }

    [Fact]
    public void MissedLesson_IsCharged()
    {
        var subjectId = CreateSubject(300);
        var student = CreateStudent();
        var lesson = student.AddLesson().Fill(null, subjectId, FreeSlot(), 60).SubmitExpectingSuccess();

        lesson = lesson.SetStatus("Missed");

        Assert.Equal("Missed", lesson.Status);
        Assert.Equal(-300m, lesson.OpenStudent().Balance);
    }

    [Fact]
    public void CancelledLesson_IsFreeAndReleasesTheSlot()
    {
        // Arrange
        var subjectId = CreateSubject(300);
        var student = CreateStudent();
        var slot = FreeSlot();
        var lesson = student.AddLesson().Fill(null, subjectId, slot, 60).SubmitExpectingSuccess();

        // Act
        lesson = lesson.SetStatus("Cancelled");
        var second = new LessonFormPage(Driver).OpenCreate().Fill(student.StudentId, subjectId, slot, 60).SubmitExpectingSuccess();

        // Assert
        Assert.Equal("Scheduled", second.Status);
        Assert.Equal(0m, second.OpenStudent().Balance);
    }

    [Fact]
    public void BackToBackLessons_AreAllowed()
    {
        var subjectId = CreateSubject(300);
        var student = CreateStudent();
        var slot = FreeSlot();
        student.AddLesson().Fill(null, subjectId, slot, 60).SubmitExpectingSuccess();

        var next = new LessonFormPage(Driver).OpenCreate().Fill(student.StudentId, subjectId, slot.AddMinutes(60), 60).SubmitExpectingSuccess();

        Assert.Equal("Scheduled", next.Status);
    }

    [Fact]
    public void EditLesson_ChangeDuration_RecalculatesPrice()
    {
        var subjectId = CreateSubject(400);
        var student = CreateStudent();
        var lesson = student.AddLesson().Fill(null, subjectId, FreeSlot(), 60).SubmitExpectingSuccess();

        var edited = new LessonFormPage(Driver).OpenEdit(lesson.LessonId);
        var start = DateTime.Parse(Driver.FindElement(OpenQA.Selenium.By.Id("StartTime")).GetAttribute("value")!);
        lesson = edited.Fill(null, null, start, 120).SubmitExpectingSuccess();

        Assert.Equal(800m, lesson.Price);
    }

    // ---------- Negative ----------

    [Fact]
    public void ScheduleLesson_OverlappingExisting_ShowsOverlapError()
    {
        // Arrange
        var subjectId = CreateSubject(300);
        var student = CreateStudent();
        var slot = FreeSlot();
        student.AddLesson().Fill(null, subjectId, slot, 60).SubmitExpectingSuccess();

        // Act: second lesson starts 30 minutes into the first one
        var form = new LessonFormPage(Driver).OpenCreate()
            .Fill(student.StudentId, subjectId, slot.AddMinutes(30), 60)
            .SubmitExpectingErrors();

        // Assert
        Assert.StartsWith("Заняття перетинається з іншим заняттям", form.ErrorFor("StartTime"));
        Screenshot("lesson-overlap");
    }

    [Fact]
    public void ScheduleLesson_InPast_ShowsError()
    {
        var subjectId = CreateSubject(300);
        var student = CreateStudent();

        var form = student.AddLesson().Fill(null, subjectId, DateTime.Now.AddDays(-1), 60).SubmitExpectingErrors();

        Assert.Equal("Не можна запланувати заняття в минулому.", form.ErrorFor("StartTime"));
        Screenshot("lesson-in-past");
    }

    [Theory]
    [InlineData(15)]
    [InlineData(240)]
    public void ScheduleLesson_DurationOutOfRange_ShowsError(int minutes)
    {
        var subjectId = CreateSubject(300);
        var student = CreateStudent();

        var form = student.AddLesson().Fill(null, subjectId, FreeSlot(), minutes).SubmitExpectingErrors();

        Assert.Equal("Тривалість має бути від 30 до 180 хв.", form.ErrorFor("DurationMinutes"));
    }

    [Fact]
    public void ScheduleLesson_NoStudentAndSubjectSelected_ShowsErrors()
    {
        var form = new LessonFormPage(Driver).OpenCreate().Fill(null, null, FreeSlot(), 60).SubmitExpectingErrors();

        Assert.NotEqual(string.Empty, form.ErrorFor("StudentId"));
        Assert.NotEqual(string.Empty, form.ErrorFor("SubjectId"));
    }

    [Fact]
    public void RestoreCancelledLesson_IntoOccupiedSlot_ShowsError()
    {
        // Arrange
        var subjectId = CreateSubject(300);
        var student = CreateStudent();
        var slot = FreeSlot();
        var cancelled = student.AddLesson().Fill(null, subjectId, slot, 60).SubmitExpectingSuccess().SetStatus("Cancelled");
        var cancelledId = cancelled.LessonId;
        new LessonFormPage(Driver).OpenCreate().Fill(student.StudentId, subjectId, slot, 60).SubmitExpectingSuccess();

        // Act
        Driver.Navigate().GoToUrl($"{UiTestSettings.BaseUrl}/Lessons/Details/{cancelledId}");
        var page = new LessonDetailsPage(Driver).SetStatus("Scheduled");

        // Assert
        Assert.StartsWith("Заняття перетинається з іншим заняттям", page.ErrorMessage);
        Assert.Equal("Cancelled", page.Status);
    }
}
