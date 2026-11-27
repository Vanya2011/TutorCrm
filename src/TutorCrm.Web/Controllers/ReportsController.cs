using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TutorCrm.Application.Interfaces;
using TutorCrm.Application.Options;
using TutorCrm.Web.Extensions;
using TutorCrm.Web.Models;

namespace TutorCrm.Web.Controllers;

public class ReportsController : Controller
{
    private readonly IReportService _reportService;
    private readonly IOptionsMonitor<TutoringOptions> _options;
    private readonly TimeProvider _timeProvider;

    public ReportsController(IReportService reportService, IOptionsMonitor<TutoringOptions> options, TimeProvider timeProvider)
    {
        _reportService = reportService;
        _options = options;
        _timeProvider = timeProvider;
    }

    public async Task<IActionResult> Debtors()
    {
        ViewData["Threshold"] = _options.CurrentValue.DebtThreshold;
        return View(await _reportService.GetDebtorsAsync());
    }

    public async Task<IActionResult> Balances() => View(await _reportService.GetBalancesAsync());

    public async Task<IActionResult> Income(DateTime? from, DateTime? to)
    {
        var today = _timeProvider.GetLocalNow().Date;
        var model = new IncomeReportViewModel
        {
            From = from ?? new DateTime(today.Year, today.Month, 1),
            To = to ?? today
        };

        if (!ModelState.IsValid) return View(model);

        try
        {
            model.Report = await _reportService.GetIncomeReportAsync(model.From, model.To);
        }
        catch (ValidationException ex)
        {
            ModelState.AddValidationErrors(ex);
        }
        return View(model);
    }
}
