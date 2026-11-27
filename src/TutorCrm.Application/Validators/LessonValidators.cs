using FluentValidation;
using Microsoft.Extensions.Options;
using TutorCrm.Application.DTOs.Lesson;
using TutorCrm.Application.Options;

namespace TutorCrm.Application.Validators;

/// <summary>Rules shared by create and update lesson forms.</summary>
public abstract class LessonDtoValidatorBase<T> : AbstractValidator<T> where T : CreateLessonDto
{
    protected LessonDtoValidatorBase(IOptions<TutoringOptions> options)
    {
        var o = options.Value;

        RuleFor(x => x.StudentId).NotEmpty().WithMessage("Оберіть учня.");
        RuleFor(x => x.SubjectId).NotEmpty().WithMessage("Оберіть предмет.");
        RuleFor(x => x.StartTime).NotEmpty().WithMessage("Вкажіть дату й час початку.");

        RuleFor(x => x.DurationMinutes)
            .InclusiveBetween(o.MinLessonDurationMinutes, o.MaxLessonDurationMinutes)
            .WithMessage($"Тривалість має бути від {o.MinLessonDurationMinutes} до {o.MaxLessonDurationMinutes} хв.");

        RuleFor(x => x.Notes).MaximumLength(1000).WithMessage("Нотатки не можуть перевищувати 1000 символів.");
    }
}

public class CreateLessonDtoValidator : LessonDtoValidatorBase<CreateLessonDto>
{
    public CreateLessonDtoValidator(IOptions<TutoringOptions> options, TimeProvider timeProvider) : base(options)
    {
        RuleFor(x => x.StartTime)
            .Must(start => start > timeProvider.GetLocalNow().DateTime)
            .When(x => x.StartTime != default)
            .WithMessage("Не можна запланувати заняття в минулому.");
    }
}

public class UpdateLessonDtoValidator : LessonDtoValidatorBase<UpdateLessonDto>
{
    public UpdateLessonDtoValidator(IOptions<TutoringOptions> options) : base(options)
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("Не вказано ідентифікатор заняття.");
        RuleFor(x => x.Status).IsInEnum().WithMessage("Некоректний статус заняття.");
    }
}
