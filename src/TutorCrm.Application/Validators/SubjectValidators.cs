using FluentValidation;
using TutorCrm.Application.DTOs.Subject;

namespace TutorCrm.Application.Validators;

public class CreateSubjectDtoValidator : AbstractValidator<CreateSubjectDto>
{
    public const decimal MaxHourlyRate = 100_000m;

    public CreateSubjectDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Вкажіть назву предмета.")
            .MaximumLength(100).WithMessage("Назва не може перевищувати 100 символів.");

        RuleFor(x => x.Description).MaximumLength(500).WithMessage("Опис не може перевищувати 500 символів.");

        RuleFor(x => x.HourlyRate)
            .GreaterThan(0).WithMessage("Ставка за годину має бути більшою за 0.")
            .LessThanOrEqualTo(MaxHourlyRate).WithMessage($"Ставка за годину не може перевищувати {MaxHourlyRate}.");
    }
}

public class UpdateSubjectDtoValidator : AbstractValidator<UpdateSubjectDto>
{
    public UpdateSubjectDtoValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Не вказано ідентифікатор предмета.");
        Include(new CreateSubjectDtoValidator());
    }
}
