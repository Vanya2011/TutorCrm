using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using TutorCrm.Application.DTOs.Lesson;
using TutorCrm.Application.Options;
using TutorCrm.Application.Services;
using TutorCrm.Application.Validators;
using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Enums;
using TutorCrm.Domain.Interfaces;
using static TutorCrm.UnitTests.Helpers.TestHelpers;

namespace TutorCrm.UnitTests.Services;

public class LessonServiceTests
{
    private readonly Mock<ILessonRepository> _lessons = new();
    private readonly Mock<IStudentRepository> _students = new();
    private readonly Mock<ISubjectRepository> _subjects = new();
    private readonly TutoringOptions _options = DefaultOptions();
    private readonly Student _student = Student(discount: 10);
    private readonly Subject _subject = Subject(rate: 400);
    private readonly List<Lesson> _schedule = [];

    private static readonly DateTime Tomorrow10 = Now.Date.AddDays(1).AddHours(10);

    public LessonServiceTests()
    {
        _students.Setup(r => r.GetByIdAsync(_student.Id)).ReturnsAsync(_student);
        _subjects.Setup(r => r.GetByIdAsync(_subject.Id)).ReturnsAsync(_subject);
        _lessons.Setup(r => r.GetStartingBetweenAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync((DateTime from, DateTime to) => _schedule.Where(l => l.StartTime >= from && l.StartTime < to).ToList());
        _lessons.Setup(r => r.AddAsync(It.IsAny<Lesson>())).ReturnsAsync((Lesson l) => l);
        _lessons.Setup(r => r.UpdateAsync(It.IsAny<Lesson>())).ReturnsAsync(true);
    }

    private LessonService CreateService() => new(
        _lessons.Object,
        _students.Object,
        _subjects.Object,
        CreateMapper(),
        new CreateLessonDtoValidator(Options.Create(_options), Clock()),
        new UpdateLessonDtoValidator(Options.Create(_options)),
        Monitor(_options),
        Clock(),
        NullLogger<LessonService>.Instance);

    private CreateLessonDto NewLesson(DateTime start, int duration = 60) => new()
    {
        StudentId = _student.Id,
        SubjectId = _subject.Id,
        StartTime = start,
        DurationMinutes = duration,
        Notes = "Тема"
    };

    private Lesson Existing(DateTime start, int duration = 60, LessonStatus status = LessonStatus.Scheduled)
    {
        var lesson = Lesson(start, duration, status);
        lesson.StudentId = _student.Id;
        lesson.SubjectId = _subject.Id;
        _schedule.Add(lesson);
        _lessons.Setup(r => r.GetByIdAsync(lesson.Id)).ReturnsAsync(lesson);
        return lesson;
    }

    private UpdateLessonDto UpdateOf(Lesson lesson) => new()
    {
        Id = lesson.Id,
        StudentId = lesson.StudentId,
        SubjectId = lesson.SubjectId,
        StartTime = lesson.StartTime,
        DurationMinutes = lesson.DurationMinutes,
        Status = lesson.Status
    };

    // ---------- Create ----------

    [Fact]
    public async Task CreateAsync_ValidLesson_SavesScheduledLessonWithCalculatedPrice()
    {
        // Arrange
        var service = CreateService();
        var dto = NewLesson(Tomorrow10, duration: 90);

        // Act
        var result = await service.CreateAsync(dto);

        // Assert
        _lessons.Verify(r => r.AddAsync(It.Is<Lesson>(l =>
            l.Id != Guid.Empty &&
            l.Status == LessonStatus.Scheduled &&
            l.Price == 540m &&            // 400 * 1.5 h * (1 - 10 %)
            l.StartTime == Tomorrow10 &&
            l.Notes == "Тема")), Times.Once);
        Assert.Equal(540m, result.Price);
        Assert.Equal(_student.FullName, result.StudentName);
        Assert.Equal(_subject.Name, result.SubjectName);
    }

    [Fact]
    public async Task CreateAsync_StartInPast_ThrowsAndDoesNotSave()
    {
        var service = CreateService();

        var ex = await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(NewLesson(Now.AddHours(-1))));

        Assert.Contains(ex.Errors, e => e.PropertyName == nameof(CreateLessonDto.StartTime));
        _lessons.Verify(r => r.AddAsync(It.IsAny<Lesson>()), Times.Never);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(240)]
    public async Task CreateAsync_DurationOutOfRange_Throws(int duration)
    {
        var service = CreateService();

        var ex = await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(NewLesson(Tomorrow10, duration)));

        Assert.Contains(ex.Errors, e => e.PropertyName == nameof(CreateLessonDto.DurationMinutes));
    }

    [Fact]
    public async Task CreateAsync_StudentNotFound_ThrowsForStudentId()
    {
        var service = CreateService();
        var dto = NewLesson(Tomorrow10);
        dto.StudentId = Guid.NewGuid();

        var ex = await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(dto));

        Assert.Contains(ex.Errors, e => e.PropertyName == nameof(CreateLessonDto.StudentId) && e.ErrorMessage == LessonService.StudentNotFoundMessage);
    }

    [Fact]
    public async Task CreateAsync_SubjectNotFound_ThrowsForSubjectId()
    {
        var service = CreateService();
        var dto = NewLesson(Tomorrow10);
        dto.SubjectId = Guid.NewGuid();

        var ex = await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(dto));

        Assert.Contains(ex.Errors, e => e.PropertyName == nameof(CreateLessonDto.SubjectId));
    }

    [Theory]
    [InlineData(0, 60)]     // same start
    [InlineData(30, 60)]    // starts inside the existing lesson
    [InlineData(-30, 60)]   // ends inside the existing lesson
    [InlineData(15, 30)]    // nested
    [InlineData(-30, 120)]  // covers the existing lesson
    public async Task CreateAsync_OverlapsExistingLesson_Throws(int offsetMinutes, int duration)
    {
        // Arrange
        Existing(Tomorrow10, 60);
        var service = CreateService();

        // Act
        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(NewLesson(Tomorrow10.AddMinutes(offsetMinutes), duration)));

        // Assert
        var error = Assert.Single(ex.Errors);
        Assert.Equal(nameof(CreateLessonDto.StartTime), error.PropertyName);
        Assert.StartsWith(LessonService.OverlapMessagePrefix, error.ErrorMessage);
        _lessons.Verify(r => r.AddAsync(It.IsAny<Lesson>()), Times.Never);
    }

    [Theory]
    [InlineData(60)]   // starts right after the existing one
    [InlineData(-60)]  // ends right before the existing one
    public async Task CreateAsync_TouchingExistingLesson_Succeeds(int offsetMinutes)
    {
        Existing(Tomorrow10, 60);
        var service = CreateService();

        await service.CreateAsync(NewLesson(Tomorrow10.AddMinutes(offsetMinutes)));

        _lessons.Verify(r => r.AddAsync(It.IsAny<Lesson>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_OverlapsCancelledLesson_Succeeds()
    {
        Existing(Tomorrow10, 60, LessonStatus.Cancelled);
        var service = CreateService();

        await service.CreateAsync(NewLesson(Tomorrow10));

        _lessons.Verify(r => r.AddAsync(It.IsAny<Lesson>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_LongLessonStartedEarlier_IsDetectedAsOverlap()
    {
        // A 3-hour lesson starting 2.5 h earlier still occupies the slot.
        Existing(Tomorrow10.AddMinutes(-150), 180);
        var service = CreateService();

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(NewLesson(Tomorrow10)));
    }

    [Fact]
    public async Task CreateAsync_QueriesScheduleWindowFromMaxDurationBeforeStart()
    {
        var service = CreateService();

        await service.CreateAsync(NewLesson(Tomorrow10, 90));

        _lessons.Verify(r => r.GetStartingBetweenAsync(Tomorrow10.AddMinutes(-180), Tomorrow10.AddMinutes(90)), Times.Once);
    }

    // ---------- Update ----------

    [Fact]
    public async Task UpdateAsync_LessonNotFound_ReturnsFalse()
    {
        var service = CreateService();
        var dto = UpdateOf(Lesson(Tomorrow10));
        dto.StudentId = _student.Id;
        dto.SubjectId = _subject.Id;

        var result = await service.UpdateAsync(dto);

        Assert.False(result);
        _lessons.Verify(r => r.UpdateAsync(It.IsAny<Lesson>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_SameTime_DoesNotConflictWithItself()
    {
        var lesson = Existing(Tomorrow10);
        var service = CreateService();
        var dto = UpdateOf(lesson);
        dto.Notes = "Нова тема";

        var result = await service.UpdateAsync(dto);

        Assert.True(result);
        _lessons.Verify(r => r.UpdateAsync(It.Is<Lesson>(l => l.Id == lesson.Id && l.Notes == "Нова тема")), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_MoveOntoAnotherLesson_Throws()
    {
        Existing(Tomorrow10.AddHours(2));
        var lesson = Existing(Tomorrow10);
        var service = CreateService();
        var dto = UpdateOf(lesson);
        dto.StartTime = Tomorrow10.AddHours(2).AddMinutes(30);

        await Assert.ThrowsAsync<ValidationException>(() => service.UpdateAsync(dto));
    }

    [Fact]
    public async Task UpdateAsync_CancelledLessonOverlapping_IsAllowed()
    {
        Existing(Tomorrow10.AddHours(2));
        var lesson = Existing(Tomorrow10);
        var service = CreateService();
        var dto = UpdateOf(lesson);
        dto.StartTime = Tomorrow10.AddHours(2);
        dto.Status = LessonStatus.Cancelled;

        Assert.True(await service.UpdateAsync(dto));
    }

    [Fact]
    public async Task UpdateAsync_MoveToPast_Throws()
    {
        var lesson = Existing(Tomorrow10);
        var service = CreateService();
        var dto = UpdateOf(lesson);
        dto.StartTime = Now.AddDays(-1);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => service.UpdateAsync(dto));

        Assert.Contains(ex.Errors, e => e.ErrorMessage == LessonService.MovedToPastMessage);
    }

    [Fact]
    public async Task UpdateAsync_PastLessonKeepsItsTime_MarkCompletedAllowed()
    {
        var lesson = Existing(Now.AddDays(-3));
        var service = CreateService();
        var dto = UpdateOf(lesson);
        dto.Status = LessonStatus.Completed;

        Assert.True(await service.UpdateAsync(dto));
        _lessons.Verify(r => r.UpdateAsync(It.Is<Lesson>(l => l.Status == LessonStatus.Completed)), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ChangedDuration_RecalculatesPrice()
    {
        var lesson = Existing(Tomorrow10);
        var service = CreateService();
        var dto = UpdateOf(lesson);
        dto.DurationMinutes = 120;

        await service.UpdateAsync(dto);

        _lessons.Verify(r => r.UpdateAsync(It.Is<Lesson>(l => l.Price == 720m)), Times.Once); // 400 * 2 * 0.9
    }

    // ---------- Status ----------

    [Fact]
    public async Task ChangeStatusAsync_NotFound_ReturnsFalse()
    {
        var service = CreateService();

        Assert.False(await service.ChangeStatusAsync(Guid.NewGuid(), LessonStatus.Completed));
    }

    [Fact]
    public async Task ChangeStatusAsync_Complete_UpdatesStatus()
    {
        var lesson = Existing(Tomorrow10);
        var service = CreateService();

        var result = await service.ChangeStatusAsync(lesson.Id, LessonStatus.Completed);

        Assert.True(result);
        _lessons.Verify(r => r.UpdateAsync(It.Is<Lesson>(l => l.Id == lesson.Id && l.Status == LessonStatus.Completed)), Times.Once);
    }

    [Fact]
    public async Task ChangeStatusAsync_RestoreCancelledLessonIntoOccupiedSlot_Throws()
    {
        var cancelled = Existing(Tomorrow10, status: LessonStatus.Cancelled);
        Existing(Tomorrow10.AddMinutes(30));
        var service = CreateService();

        await Assert.ThrowsAsync<ValidationException>(() => service.ChangeStatusAsync(cancelled.Id, LessonStatus.Scheduled));
        _lessons.Verify(r => r.UpdateAsync(It.IsAny<Lesson>()), Times.Never);
    }

    [Fact]
    public async Task ChangeStatusAsync_RestoreCancelledLessonIntoFreeSlot_Succeeds()
    {
        var cancelled = Existing(Tomorrow10, status: LessonStatus.Cancelled);
        var service = CreateService();

        Assert.True(await service.ChangeStatusAsync(cancelled.Id, LessonStatus.Scheduled));
    }

    [Fact]
    public async Task ChangeStatusAsync_UnknownStatus_ThrowsArgumentOutOfRange()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.ChangeStatusAsync(Guid.NewGuid(), (LessonStatus)77));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DeleteAsync_ReturnsRepositoryResult(bool repositoryResult)
    {
        var id = Guid.NewGuid();
        _lessons.Setup(r => r.DeleteAsync(id)).ReturnsAsync(repositoryResult);

        Assert.Equal(repositoryResult, await CreateService().DeleteAsync(id));
    }
}
