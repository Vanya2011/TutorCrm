using AutoMapper;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using TutorCrm.Application.DTOs.Student;
using TutorCrm.Application.Interfaces;
using TutorCrm.Web.Extensions;
using TutorCrm.Web.Models;

namespace TutorCrm.Web.Controllers;

public class StudentsController : Controller
{
    private readonly IStudentService _studentService;
    private readonly ILessonService _lessonService;
    private readonly IPaymentService _paymentService;
    private readonly IReportService _reportService;
    private readonly IMapper _mapper;

    public StudentsController(
        IStudentService studentService,
        ILessonService lessonService,
        IPaymentService paymentService,
        IReportService reportService,
        IMapper mapper)
    {
        _studentService = studentService;
        _lessonService = lessonService;
        _paymentService = paymentService;
        _reportService = reportService;
        _mapper = mapper;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var students = await _studentService.GetAllAsync();
        if (!string.IsNullOrWhiteSpace(search))
        {
            students = students
                .Where(s => s.FullName.Contains(search, StringComparison.OrdinalIgnoreCase)
                            || s.Email.Contains(search, StringComparison.OrdinalIgnoreCase)
                            || s.Phone.Contains(search, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        ViewData["Search"] = search;
        return View(students);
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var student = await _studentService.GetByIdAsync(id);
        if (student is null) return NotFound();

        var model = new StudentDetailsViewModel
        {
            Student = student,
            Balance = await _reportService.GetStudentBalanceAsync(id) ?? new(),
            Lessons = await _lessonService.GetByStudentIdAsync(id),
            Payments = await _paymentService.GetByStudentIdAsync(id)
        };
        return View(model);
    }

    public IActionResult Create() => View(new CreateStudentDto());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateStudentDto dto)
    {
        if (!ModelState.IsValid) return View(dto);

        try
        {
            var created = await _studentService.CreateAsync(dto);
            TempData["Success"] = $"Учня «{created.FullName}» додано.";
            return RedirectToAction(nameof(Details), new { id = created.Id });
        }
        catch (ValidationException ex)
        {
            ModelState.AddValidationErrors(ex);
            return View(dto);
        }
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var student = await _studentService.GetByIdAsync(id);
        if (student is null) return NotFound();
        return View(_mapper.Map<UpdateStudentDto>(student));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdateStudentDto dto)
    {
        if (id != dto.Id) return BadRequest();
        if (!ModelState.IsValid) return View(dto);

        try
        {
            if (!await _studentService.UpdateAsync(dto)) return NotFound();
            TempData["Success"] = "Дані учня оновлено.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ValidationException ex)
        {
            ModelState.AddValidationErrors(ex);
            return View(dto);
        }
    }

    public async Task<IActionResult> Delete(Guid id)
    {
        var student = await _studentService.GetByIdAsync(id);
        if (student is null) return NotFound();
        return View(student);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id)
    {
        if (!await _studentService.DeleteAsync(id)) return NotFound();
        TempData["Success"] = "Учня видалено.";
        return RedirectToAction(nameof(Index));
    }
}
