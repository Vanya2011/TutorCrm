using AutoMapper;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using TutorCrm.Application.DTOs.Payment;
using TutorCrm.Application.Interfaces;
using TutorCrm.Web.Extensions;

namespace TutorCrm.Web.Controllers;

public class PaymentsController : Controller
{
    private readonly IPaymentService _paymentService;
    private readonly IStudentService _studentService;
    private readonly IMapper _mapper;
    private readonly TimeProvider _timeProvider;

    public PaymentsController(IPaymentService paymentService, IStudentService studentService, IMapper mapper, TimeProvider timeProvider)
    {
        _paymentService = paymentService;
        _studentService = studentService;
        _mapper = mapper;
        _timeProvider = timeProvider;
    }

    public async Task<IActionResult> Index() => View(await _paymentService.GetAllAsync());

    public async Task<IActionResult> Create(Guid? studentId)
    {
        var dto = new CreatePaymentDto
        {
            StudentId = studentId ?? Guid.Empty,
            PaymentDate = _timeProvider.GetLocalNow().Date
        };
        await PopulateStudentsAsync();
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreatePaymentDto dto)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await _paymentService.CreateAsync(dto);
                TempData["Success"] = "Оплату додано.";
                return RedirectToAction("Details", "Students", new { id = dto.StudentId });
            }
            catch (ValidationException ex)
            {
                ModelState.AddValidationErrors(ex);
            }
        }

        await PopulateStudentsAsync();
        return View(dto);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var payment = await _paymentService.GetByIdAsync(id);
        if (payment is null) return NotFound();

        await PopulateStudentsAsync();
        return View(_mapper.Map<UpdatePaymentDto>(payment));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdatePaymentDto dto)
    {
        if (id != dto.Id) return BadRequest();

        if (ModelState.IsValid)
        {
            try
            {
                if (!await _paymentService.UpdateAsync(dto)) return NotFound();
                TempData["Success"] = "Оплату оновлено.";
                return RedirectToAction(nameof(Index));
            }
            catch (ValidationException ex)
            {
                ModelState.AddValidationErrors(ex);
            }
        }

        await PopulateStudentsAsync();
        return View(dto);
    }

    public async Task<IActionResult> Delete(Guid id)
    {
        var payment = await _paymentService.GetByIdAsync(id);
        if (payment is null) return NotFound();
        return View(payment);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id)
    {
        if (!await _paymentService.DeleteAsync(id)) return NotFound();
        TempData["Success"] = "Оплату видалено.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateStudentsAsync()
    {
        var students = await _studentService.GetAllAsync();
        ViewBag.Students = new SelectList(students, "Id", "FullName");
    }
}
