using TutorCrm.Domain.Enums;

namespace TutorCrm.Application.DTOs.Payment;

public class CreatePaymentDto
{
    public Guid StudentId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public string? Comment { get; set; }
}

public class UpdatePaymentDto : CreatePaymentDto
{
    public Guid Id { get; set; }
}

public class PaymentResponseDto
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public PaymentMethod Method { get; set; }
    public string Comment { get; set; } = string.Empty;
}
