using AutoMapper;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using TutorCrm.Application.DTOs.Subject;
using TutorCrm.Application.Interfaces;
using TutorCrm.Web.Extensions;

namespace TutorCrm.Web.Controllers;

public class SubjectsController : Controller
{
    private readonly ISubjectService _subjectService;
    private readonly IMapper _mapper;

    public SubjectsController(ISubjectService subjectService, IMapper mapper)
    {
        _subjectService = subjectService;
        _mapper = mapper;
    }

    public async Task<IActionResult> Index() => View(await _subjectService.GetAllAsync());

    public IActionResult Create() => View(new CreateSubjectDto());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateSubjectDto dto)
    {
        if (!ModelState.IsValid) return View(dto);

        try
        {
            var created = await _subjectService.CreateAsync(dto);
            TempData["Success"] = $"Предмет «{created.Name}» додано.";
            return RedirectToAction(nameof(Index));
        }
        catch (ValidationException ex)
        {
            ModelState.AddValidationErrors(ex);
            return View(dto);
        }
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var subject = await _subjectService.GetByIdAsync(id);
        if (subject is null) return NotFound();
        return View(_mapper.Map<UpdateSubjectDto>(subject));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdateSubjectDto dto)
    {
        if (id != dto.Id) return BadRequest();
        if (!ModelState.IsValid) return View(dto);

        try
        {
            if (!await _subjectService.UpdateAsync(dto)) return NotFound();
            TempData["Success"] = "Предмет оновлено.";
            return RedirectToAction(nameof(Index));
        }
        catch (ValidationException ex)
        {
            ModelState.AddValidationErrors(ex);
            return View(dto);
        }
    }

    public async Task<IActionResult> Delete(Guid id)
    {
        var subject = await _subjectService.GetByIdAsync(id);
        if (subject is null) return NotFound();
        return View(subject);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id)
    {
        try
        {
            if (!await _subjectService.DeleteAsync(id)) return NotFound();
            TempData["Success"] = "Предмет видалено.";
        }
        catch (ValidationException ex)
        {
            TempData["Error"] = string.Join(" ", ex.Errors.Select(e => e.ErrorMessage));
        }
        return RedirectToAction(nameof(Index));
    }
}
