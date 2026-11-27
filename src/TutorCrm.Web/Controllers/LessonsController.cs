using AutoMapper;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using TutorCrm.Application.DTOs.Lesson;
using TutorCrm.Application.Interfaces;
using TutorCrm.Domain.Enums;
using TutorCrm.Web.Extensions;

namespace TutorCrm.Web.Controllers;

public class LessonsController : Controller
{
    private readonly ILessonService _lessonService;
    private readonly IStudentService _studentService;
    private readonly ISubjectService _subjectService;
    private readonly IMapper _mapper;
    private readonly TimeProvider _timeProvider;

    public LessonsController(
        ILessonService lessonService,
        IStudentService studentService,
        ISubjectService subjectService,
        IMapper mapper,
        TimeProvider timeProvider)
    {
        _lessonService = lessonService;
        _studentService = studentService;
        _subjectService = subjectService;
        _mapper = mapper;
        _timeProvider = timeProvider;
    }

    public async Task<IActionResult> Index(LessonStatus? status)
    {
        var lessons = await _lessonService.GetAllAsync();
        if (status.HasValue)
            lessons = lessons.Where(l => l.Status == status.Value).ToList();

        ViewData["Status"] = status;
        return View(lessons);
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var lesson = await _lessonService.GetByIdAsync(id);
        if (lesson is null) return NotFound();
        return View(lesson);
    }

    public async Task<IActionResult> Create(Guid? studentId)
    {
        var now = _timeProvider.GetLocalNow().DateTime;
        var dto = new CreateLessonDto
        {
            StudentId = studentId ?? Guid.Empty,
            // Default: tomorrow at the next full hour.
            StartTime = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0).AddDays(1).AddHours(1),
            DurationMinutes = 60
        };
        await PopulateListsAsync();
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateLessonDto dto)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var created = await _lessonService.CreateAsync(dto);
                TempData["Success"] = "Заняття заплановано.";
                return RedirectToAction(nameof(Details), new { id = created.Id });
            }
            catch (ValidationException ex)
            {
                ModelState.AddValidationErrors(ex);
            }
        }

        await PopulateListsAsync();
        return View(dto);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var lesson = await _lessonService.GetByIdAsync(id);
        if (lesson is null) return NotFound();

        await PopulateListsAsync();
        return View(_mapper.Map<UpdateLessonDto>(lesson));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdateLessonDto dto)
    {
        if (id != dto.Id) return BadRequest();

        if (ModelState.IsValid)
        {
            try
            {
                if (!await _lessonService.UpdateAsync(dto)) return NotFound();
                TempData["Success"] = "Заняття оновлено.";
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (ValidationException ex)
            {
                ModelState.AddValidationErrors(ex);
            }
        }

        await PopulateListsAsync();
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(Guid id, LessonStatus status, string? returnUrl)
    {
        try
        {
            if (!await _lessonService.ChangeStatusAsync(id, status)) return NotFound();
            TempData["Success"] = "Статус заняття змінено.";
        }
        catch (ValidationException ex)
        {
            TempData["Error"] = string.Join(" ", ex.Errors.Select(e => e.ErrorMessage));
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(Guid id)
    {
        var lesson = await _lessonService.GetByIdAsync(id);
        if (lesson is null) return NotFound();
        return View(lesson);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id)
    {
        if (!await _lessonService.DeleteAsync(id)) return NotFound();
        TempData["Success"] = "Заняття видалено.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateListsAsync()
    {
        var students = await _studentService.GetAllAsync();
        var subjects = await _subjectService.GetAllAsync();
        ViewBag.Students = new SelectList(students, "Id", "FullName");
        ViewBag.Subjects = new SelectList(subjects.Select(s => new { s.Id, Title = $"{s.Name} ({s.HourlyRate:0.##} грн/год)" }), "Id", "Title");
    }
}
