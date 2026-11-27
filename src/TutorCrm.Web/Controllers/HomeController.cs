using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TutorCrm.Application.Interfaces;
using TutorCrm.Domain.Enums;
using TutorCrm.Web.Models;

namespace TutorCrm.Web.Controllers;

public class HomeController : Controller
{
    private readonly IStudentService _studentService;
    private readonly ISubjectService _subjectService;
    private readonly ILessonService _lessonService;
    private readonly IReportService _reportService;
    private readonly TimeProvider _timeProvider;

    public HomeController(
        IStudentService studentService,
        ISubjectService subjectService,
        ILessonService lessonService,
        IReportService reportService,
        TimeProvider timeProvider)
    {
        _studentService = studentService;
        _subjectService = subjectService;
        _lessonService = lessonService;
        _reportService = reportService;
        _timeProvider = timeProvider;
    }

    public async Task<IActionResult> Index()
    {
        var now = _timeProvider.GetLocalNow().DateTime;
        var monthStart = new DateTime(now.Year, now.Month, 1);

        var lessons = await _lessonService.GetAllAsync();
        var income = await _reportService.GetIncomeReportAsync(monthStart, now);

        var model = new DashboardViewModel
        {
            StudentsCount = (await _studentService.GetAllAsync()).Count,
            SubjectsCount = (await _subjectService.GetAllAsync()).Count,
            DebtorsCount = (await _reportService.GetDebtorsAsync()).Count,
            MonthIncome = income.TotalPayments,
            UpcomingLessons = lessons
                .Where(l => l.Status == LessonStatus.Scheduled && l.StartTime >= now)
                .OrderBy(l => l.StartTime)
                .Take(10)
                .ToList()
        };
        return View(model);
    }

    [Route("Home/StatusCode/{code:int}")]
    public IActionResult HttpStatus(int code)
    {
        Response.StatusCode = code;
        return View("StatusCode", code);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
