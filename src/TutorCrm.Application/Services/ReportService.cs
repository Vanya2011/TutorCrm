using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorCrm.Application.Common;
using TutorCrm.Application.DTOs.Reports;
using TutorCrm.Application.Interfaces;
using TutorCrm.Application.Options;
using TutorCrm.Application.Rules;
using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Enums;
using TutorCrm.Domain.Interfaces;

namespace TutorCrm.Application.Services;

public class ReportService : IReportService
{
    public const string InvalidPeriodMessage = "Дата початку періоду не може бути пізнішою за дату кінця.";

    private readonly IStudentRepository _studentRepository;
    private readonly IPaymentRepository _paymentRepository;
    private readonly ILessonRepository _lessonRepository;
    private readonly IOptionsMonitor<TutoringOptions> _options;
    private readonly ILogger<ReportService> _logger;

    public ReportService(
        IStudentRepository studentRepository,
        IPaymentRepository paymentRepository,
        ILessonRepository lessonRepository,
        IOptionsMonitor<TutoringOptions> options,
        ILogger<ReportService> logger)
    {
        _studentRepository = studentRepository;
        _paymentRepository = paymentRepository;
        _lessonRepository = lessonRepository;
        _options = options;
        _logger = logger;
    }

    public async Task<StudentBalanceDto?> GetStudentBalanceAsync(Guid studentId)
    {
        var student = await _studentRepository.GetByIdWithFinancesAsync(studentId);
        return student is null ? null : BuildBalance(student);
    }

    public async Task<IReadOnlyList<StudentBalanceDto>> GetBalancesAsync()
    {
        var students = await _studentRepository.GetAllWithFinancesAsync();
        return students.Select(BuildBalance).OrderBy(b => b.FullName).ToList();
    }

    public async Task<IReadOnlyList<StudentBalanceDto>> GetDebtorsAsync()
    {
        var threshold = _options.CurrentValue.DebtThreshold;
        var balances = await GetBalancesAsync();
        var debtors = balances.Where(b => b.Balance < threshold).OrderBy(b => b.Balance).ToList();
        _logger.LogInformation("Debtors report: {Count} students below {Threshold}", debtors.Count, threshold);
        return debtors;
    }

    public async Task<IncomeReportDto> GetIncomeReportAsync(DateTime from, DateTime to)
    {
        if (from.Date > to.Date)
            throw ValidationErrors.For("From", InvalidPeriodMessage);

        var start = from.Date;
        var endExclusive = to.Date.AddDays(1);

        var payments = await _paymentRepository.GetBetweenAsync(start, endExclusive);
        var lessons = await _lessonRepository.GetStartingBetweenAsync(start, endExclusive);
        var completed = lessons.Where(l => l.Status == LessonStatus.Completed).ToList();

        return new IncomeReportDto
        {
            From = start,
            To = to.Date,
            TotalPayments = payments.Sum(p => p.Amount),
            PaymentsCount = payments.Count,
            PaymentsByMethod = payments.GroupBy(p => p.Method).ToDictionary(g => g.Key, g => g.Sum(p => p.Amount)),
            CompletedLessonsCount = completed.Count,
            CompletedLessonsAmount = completed.Sum(l => l.Price)
        };
    }

    private StudentBalanceDto BuildBalance(Student student)
    {
        var chargeMissed = _options.CurrentValue.ChargeForMissedLessons;
        var paid = BalanceCalculator.CalculatePaid(student.Payments);
        var charged = BalanceCalculator.CalculateCharged(student.Lessons, chargeMissed);

        return new StudentBalanceDto
        {
            StudentId = student.Id,
            FullName = student.FullName,
            TotalPaid = paid,
            TotalCharged = charged,
            Balance = paid - charged,
            CompletedLessons = student.Lessons.Count(l => l.Status == LessonStatus.Completed),
            MissedLessons = student.Lessons.Count(l => l.Status == LessonStatus.Missed)
        };
    }
}
