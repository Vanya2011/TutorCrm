using FluentValidation;
using TutorCrm.Application.DTOs.Student;

namespace TutorCrm.Application.Validators;

public class CreateStudentDtoValidator : AbstractValidator<CreateStudentDto>
{
    public const string PhonePattern = @"^\+?[0-9][0-9 \-()]{6,19}$";

    public CreateStudentDtoValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Вкажіть ПІБ учня.")
            .MaximumLength(100).WithMessage("ПІБ не може перевищувати 100 символів.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Вкажіть email.")
            .EmailAddress().WithMessage("Некоректний формат email.")
            .MaximumLength(150).WithMessage("Email не може перевищувати 150 символів.");

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Вкажіть телефон.")
            .Matches(PhonePattern).WithMessage("Некоректний формат телефону (наприклад, +380501234567).");

        RuleFor(x => x.Grade).MaximumLength(50).WithMessage("Клас/рівень не може перевищувати 50 символів.");
        RuleFor(x => x.ParentContact).MaximumLength(150).WithMessage("Контакт батьків не може перевищувати 150 символів.");
        RuleFor(x => x.Notes).MaximumLength(1000).WithMessage("Нотатки не можуть перевищувати 1000 символів.");

        RuleFor(x => x.DiscountPercent)
            .InclusiveBetween(0, 100).WithMessage("Знижка має бути в межах від 0 до 100 %.");
    }
}

public class UpdateStudentDtoValidator : AbstractValidator<UpdateStudentDto>
{
    public UpdateStudentDtoValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Не вказано ідентифікатор учня.");
        Include(new CreateStudentDtoValidator());
    }
}
