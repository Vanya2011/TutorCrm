using TutorCrm.Domain.Enums;

namespace TutorCrm.Application.DTOs.Reports;

public class StudentBalanceDto
{
    public Guid StudentId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public decimal TotalPaid { get; set; }
    public decimal TotalCharged { get; set; }
    public decimal Balance { get; set; }
    public int CompletedLessons { get; set; }
    public int MissedLessons { get; set; }
}

public class IncomeReportDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public decimal TotalPayments { get; set; }
    public int PaymentsCount { get; set; }
    public Dictionary<PaymentMethod, decimal> PaymentsByMethod { get; set; } = new();
    public int CompletedLessonsCount { get; set; }
    public decimal CompletedLessonsAmount { get; set; }
}
