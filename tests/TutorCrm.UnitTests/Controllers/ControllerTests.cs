using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using TutorCrm.Application.DTOs.Lesson;
using TutorCrm.Application.DTOs.Reports;
using TutorCrm.Application.DTOs.Student;
using TutorCrm.Application.Interfaces;
using TutorCrm.Domain.Enums;
using TutorCrm.Web.Controllers;
using TutorCrm.Web.Models;
using static TutorCrm.UnitTests.Helpers.TestHelpers;

namespace TutorCrm.UnitTests.Controllers;

internal static class ControllerSetup
{
    public static T WithTempData<T>(this T controller) where T : Controller
    {
        controller.TempData = new TempDataDictionary(new DefaultHttpContext(), Mock.Of<ITempDataProvider>());
        return controller;
    }

    public static ValidationException Validation(string property, string message) =>
        new([new ValidationFailure(property, message)]);
}

public class StudentsControllerTests
{
    private readonly Mock<IStudentService> _students = new();
    private readonly Mock<ILessonService> _lessons = new();
    private readonly Mock<IPaymentService> _payments = new();
    private readonly Mock<IReportService> _reports = new();

    private StudentsController CreateController() =>
        new StudentsController(_students.Object, _lessons.Object, _payments.Object, _reports.Object, CreateMapper()).WithTempData();

    private static CreateStudentDto ValidDto() => new() { FullName = "Іван", Email = "ivan@example.com", Phone = "+380501234567" };

    [Fact]
    public async Task Index_WithSearch_FiltersByNameEmailOrPhone()
    {
        // Arrange
        _students.Setup(s => s.GetAllAsync()).ReturnsAsync(
        [
            new StudentResponseDto { FullName = "Олена Коваленко", Email = "olena@example.com", Phone = "+380501112233" },
            new StudentResponseDto { FullName = "Максим Шевченко", Email = "max@example.com", Phone = "+380672223344" }
        ]);

        // Act
        var result = await CreateController().Index("коваленко");

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<IReadOnlyList<StudentResponseDto>>(view.Model);
        Assert.Equal("Олена Коваленко", Assert.Single(model).FullName);
    }

    [Fact]
    public async Task Details_UnknownStudent_ReturnsNotFound()
    {
        var result = await CreateController().Details(Guid.NewGuid());

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Details_ExistingStudent_BuildsViewModelWithBalance()
    {
        var id = Guid.NewGuid();
        _students.Setup(s => s.GetByIdAsync(id)).ReturnsAsync(new StudentResponseDto { Id = id, FullName = "Іван" });
        _reports.Setup(r => r.GetStudentBalanceAsync(id)).ReturnsAsync(new StudentBalanceDto { Balance = -250 });
        _lessons.Setup(l => l.GetByStudentIdAsync(id)).ReturnsAsync([new LessonResponseDto()]);
        _payments.Setup(p => p.GetByStudentIdAsync(id)).ReturnsAsync([]);

        var result = await CreateController().Details(id);

        var model = Assert.IsType<StudentDetailsViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(-250m, model.Balance.Balance);
        Assert.Single(model.Lessons);
    }

    [Fact]
    public async Task CreatePost_Valid_RedirectsToDetailsWithSuccessMessage()
    {
        // Arrange
        var id = Guid.NewGuid();
        _students.Setup(s => s.CreateAsync(It.IsAny<CreateStudentDto>())).ReturnsAsync(new StudentResponseDto { Id = id, FullName = "Іван" });
        var controller = CreateController();

        // Act
        var result = await controller.Create(ValidDto());

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(StudentsController.Details), redirect.ActionName);
        Assert.Equal(id, redirect.RouteValues!["id"]);
        Assert.NotNull(controller.TempData["Success"]);
    }

    [Fact]
    public async Task CreatePost_ServiceValidationError_ReturnsViewWithFieldError()
    {
        // Arrange
        _students.Setup(s => s.CreateAsync(It.IsAny<CreateStudentDto>()))
            .ThrowsAsync(ControllerSetup.Validation("Email", "Учень з таким email вже існує."));
        var controller = CreateController();
        var dto = ValidDto();

        // Act
        var result = await controller.Create(dto);

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        Assert.Same(dto, view.Model);
        Assert.False(controller.ModelState.IsValid);
        Assert.Equal("Учень з таким email вже існує.", controller.ModelState["Email"]!.Errors.Single().ErrorMessage);
    }

    [Fact]
    public async Task CreatePost_InvalidModelState_DoesNotCallService()
    {
        var controller = CreateController();
        controller.ModelState.AddModelError("DiscountPercent", "Значення має бути числом.");

        var result = await controller.Create(ValidDto());

        Assert.IsType<ViewResult>(result);
        _students.Verify(s => s.CreateAsync(It.IsAny<CreateStudentDto>()), Times.Never);
    }

    [Fact]
    public async Task EditGet_MapsStudentToUpdateDto()
    {
        var id = Guid.NewGuid();
        _students.Setup(s => s.GetByIdAsync(id)).ReturnsAsync(new StudentResponseDto { Id = id, FullName = "Іван", Email = "i@example.com" });

        var result = await CreateController().Edit(id);

        var dto = Assert.IsType<UpdateStudentDto>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(id, dto.Id);
        Assert.Equal("i@example.com", dto.Email);
    }

    [Fact]
    public async Task EditPost_IdMismatch_ReturnsBadRequest()
    {
        var result = await CreateController().Edit(Guid.NewGuid(), new UpdateStudentDto { Id = Guid.NewGuid() });

        Assert.IsType<BadRequestResult>(result);
    }

    [Fact]
    public async Task EditPost_StudentDisappeared_ReturnsNotFound()
    {
        var id = Guid.NewGuid();
        _students.Setup(s => s.UpdateAsync(It.IsAny<UpdateStudentDto>())).ReturnsAsync(false);

        var result = await CreateController().Edit(id, new UpdateStudentDto { Id = id });

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task DeleteConfirmed_Existing_RedirectsToIndex()
    {
        var id = Guid.NewGuid();
        _students.Setup(s => s.DeleteAsync(id)).ReturnsAsync(true);

        var result = await CreateController().DeleteConfirmed(id);

        Assert.Equal(nameof(StudentsController.Index), Assert.IsType<RedirectToActionResult>(result).ActionName);
    }

    [Fact]
    public async Task DeleteConfirmed_Unknown_ReturnsNotFound()
    {
        Assert.IsType<NotFoundResult>(await CreateController().DeleteConfirmed(Guid.NewGuid()));
    }
}

public class LessonsControllerTests
{
    private readonly Mock<ILessonService> _lessons = new();
    private readonly Mock<IStudentService> _students = new();
    private readonly Mock<ISubjectService> _subjects = new();
    private readonly Mock<IUrlHelper> _url = new();

    public LessonsControllerTests()
    {
        _students.Setup(s => s.GetAllAsync()).ReturnsAsync([]);
        _subjects.Setup(s => s.GetAllAsync()).ReturnsAsync([]);
    }

    private LessonsController CreateController()
    {
        var controller = new LessonsController(_lessons.Object, _students.Object, _subjects.Object, CreateMapper(), Clock()).WithTempData();
        controller.Url = _url.Object;
        return controller;
    }

    [Fact]
    public async Task CreateGet_PrefillsStudentAndTomorrowNextHour()
    {
        var studentId = Guid.NewGuid();

        var result = await CreateController().Create(studentId);

        var view = Assert.IsType<ViewResult>(result);
        var dto = Assert.IsType<CreateLessonDto>(view.Model);
        Assert.Equal(studentId, dto.StudentId);
        Assert.Equal(Now.Date.AddDays(1).AddHours(13), dto.StartTime);
        Assert.Equal(60, dto.DurationMinutes);
        Assert.NotNull(view.ViewData["Students"]);
        Assert.NotNull(view.ViewData["Subjects"]);
    }

    [Fact]
    public async Task CreatePost_Overlap_ReturnsViewWithStartTimeErrorAndLists()
    {
        // Arrange
        _lessons.Setup(l => l.CreateAsync(It.IsAny<CreateLessonDto>()))
            .ThrowsAsync(ControllerSetup.Validation("StartTime", "Заняття перетинається з іншим заняттям"));
        var controller = CreateController();

        // Act
        var result = await controller.Create(new CreateLessonDto());

        // Assert
        var view = Assert.IsType<ViewResult>(result);
        Assert.True(controller.ModelState.ContainsKey("StartTime"));
        Assert.NotNull(view.ViewData["Students"]);
    }

    [Fact]
    public async Task CreatePost_Valid_RedirectsToLessonDetails()
    {
        var id = Guid.NewGuid();
        _lessons.Setup(l => l.CreateAsync(It.IsAny<CreateLessonDto>())).ReturnsAsync(new LessonResponseDto { Id = id });

        var result = await CreateController().Create(new CreateLessonDto());

        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(LessonsController.Details), redirect.ActionName);
        Assert.Equal(id, redirect.RouteValues!["id"]);
    }

    [Fact]
    public async Task SetStatus_LocalReturnUrl_RedirectsBack()
    {
        var id = Guid.NewGuid();
        _lessons.Setup(l => l.ChangeStatusAsync(id, LessonStatus.Completed)).ReturnsAsync(true);
        _url.Setup(u => u.IsLocalUrl("/Students/Details/1")).Returns(true);

        var result = await CreateController().SetStatus(id, LessonStatus.Completed, "/Students/Details/1");

        Assert.Equal("/Students/Details/1", Assert.IsType<LocalRedirectResult>(result).Url);
    }

    [Fact]
    public async Task SetStatus_ExternalReturnUrl_IsIgnored()
    {
        var id = Guid.NewGuid();
        _lessons.Setup(l => l.ChangeStatusAsync(id, LessonStatus.Completed)).ReturnsAsync(true);
        _url.Setup(u => u.IsLocalUrl(It.IsAny<string>())).Returns(false);

        var result = await CreateController().SetStatus(id, LessonStatus.Completed, "https://evil.example.com");

        Assert.Equal(nameof(LessonsController.Details), Assert.IsType<RedirectToActionResult>(result).ActionName);
    }

    [Fact]
    public async Task SetStatus_UnknownLesson_ReturnsNotFound()
    {
        _lessons.Setup(l => l.ChangeStatusAsync(It.IsAny<Guid>(), It.IsAny<LessonStatus>())).ReturnsAsync(false);

        Assert.IsType<NotFoundResult>(await CreateController().SetStatus(Guid.NewGuid(), LessonStatus.Completed, null));
    }

    [Fact]
    public async Task SetStatus_ValidationError_PutsMessageIntoTempData()
    {
        var id = Guid.NewGuid();
        _lessons.Setup(l => l.ChangeStatusAsync(id, LessonStatus.Scheduled))
            .ThrowsAsync(ControllerSetup.Validation("StartTime", "Заняття перетинається з іншим заняттям"));
        var controller = CreateController();

        await controller.SetStatus(id, LessonStatus.Scheduled, null);

        Assert.Equal("Заняття перетинається з іншим заняттям", controller.TempData["Error"]);
    }

    [Fact]
    public async Task Index_FilterByStatus_ReturnsOnlyMatching()
    {
        _lessons.Setup(l => l.GetAllAsync()).ReturnsAsync(
        [
            new LessonResponseDto { Status = LessonStatus.Completed },
            new LessonResponseDto { Status = LessonStatus.Scheduled },
            new LessonResponseDto { Status = LessonStatus.Completed }
        ]);

        var result = await CreateController().Index(LessonStatus.Completed);

        var model = Assert.IsAssignableFrom<IReadOnlyList<LessonResponseDto>>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(2, model.Count);
        Assert.All(model, l => Assert.Equal(LessonStatus.Completed, l.Status));
    }
}

public class SubjectsAndReportsControllerTests
{
    [Fact]
    public async Task SubjectsDeleteConfirmed_SubjectWithLessons_ShowsErrorAndRedirects()
    {
        // Arrange
        var service = new Mock<ISubjectService>();
        service.Setup(s => s.DeleteAsync(It.IsAny<Guid>()))
            .ThrowsAsync(ControllerSetup.Validation(string.Empty, "Неможливо видалити предмет, за яким є заняття."));
        var controller = new SubjectsController(service.Object, CreateMapper()).WithTempData();

        // Act
        var result = await controller.DeleteConfirmed(Guid.NewGuid());

        // Assert
        Assert.Equal(nameof(SubjectsController.Index), Assert.IsType<RedirectToActionResult>(result).ActionName);
        Assert.Equal("Неможливо видалити предмет, за яким є заняття.", controller.TempData["Error"]);
    }

    [Fact]
    public async Task ReportsIncome_NoDates_DefaultsToCurrentMonth()
    {
        var service = new Mock<IReportService>();
        service.Setup(s => s.GetIncomeReportAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())).ReturnsAsync(new IncomeReportDto());
        var controller = new ReportsController(service.Object, Monitor(DefaultOptions()), Clock());

        var result = await controller.Income(null, null);

        var model = Assert.IsType<IncomeReportViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Equal(new DateTime(2026, 12, 1), model.From);
        Assert.Equal(Now.Date, model.To);
        Assert.NotNull(model.Report);
    }

    [Fact]
    public async Task ReportsIncome_InvalidPeriod_AddsModelError()
    {
        var service = new Mock<IReportService>();
        service.Setup(s => s.GetIncomeReportAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ThrowsAsync(ControllerSetup.Validation("From", "Дата початку періоду не може бути пізнішою за дату кінця."));
        var controller = new ReportsController(service.Object, Monitor(DefaultOptions()), Clock());

        var result = await controller.Income(new DateTime(2026, 12, 5), new DateTime(2026, 12, 1));

        var model = Assert.IsType<IncomeReportViewModel>(Assert.IsType<ViewResult>(result).Model);
        Assert.Null(model.Report);
        Assert.True(controller.ModelState.ContainsKey("From"));
    }
}
