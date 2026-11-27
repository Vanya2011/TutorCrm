using TutorCrm.Application.DTOs.Lesson;
using TutorCrm.Application.DTOs.Payment;
using TutorCrm.Application.DTOs.Reports;
using TutorCrm.Application.DTOs.Student;

namespace TutorCrm.Web.Models;

public class StudentDetailsViewModel
{
    public StudentResponseDto Student { get; set; } = new();
    public StudentBalanceDto Balance { get; set; } = new();
    public IReadOnlyList<LessonResponseDto> Lessons { get; set; } = [];
    public IReadOnlyList<PaymentResponseDto> Payments { get; set; } = [];
}

public class DashboardViewModel
{
    public int StudentsCount { get; set; }
    public int SubjectsCount { get; set; }
    public int DebtorsCount { get; set; }
    public decimal MonthIncome { get; set; }
    public IReadOnlyList<LessonResponseDto> UpcomingLessons { get; set; } = [];
}

public class IncomeReportViewModel
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public IncomeReportDto? Report { get; set; }
}
