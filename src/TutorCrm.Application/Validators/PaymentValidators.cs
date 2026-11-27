using FluentValidation;
using TutorCrm.Application.DTOs.Payment;

namespace TutorCrm.Application.Validators;

public class CreatePaymentDtoValidator : AbstractValidator<CreatePaymentDto>
{
    public const decimal MaxAmount = 1_000_000m;

    public CreatePaymentDtoValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty().WithMessage("Оберіть учня.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Сума оплати має бути більшою за 0.")
            .LessThanOrEqualTo(MaxAmount).WithMessage($"Сума оплати не може перевищувати {MaxAmount}.");

        RuleFor(x => x.PaymentDate).NotEmpty().WithMessage("Вкажіть дату оплати.");
        RuleFor(x => x.Method).IsInEnum().WithMessage("Некоректний спосіб оплати.");
        RuleFor(x => x.Comment).MaximumLength(500).WithMessage("Коментар не може перевищувати 500 символів.");
    }
}

public class UpdatePaymentDtoValidator : AbstractValidator<UpdatePaymentDto>
{
    public UpdatePaymentDtoValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Не вказано ідентифікатор оплати.");
        Include(new CreatePaymentDtoValidator());
    }
}
