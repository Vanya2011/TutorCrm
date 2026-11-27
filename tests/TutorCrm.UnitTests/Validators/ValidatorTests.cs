using FluentValidation.TestHelper;
using Microsoft.Extensions.Options;
using TutorCrm.Application.DTOs.Lesson;
using TutorCrm.Application.DTOs.Payment;
using TutorCrm.Application.DTOs.Student;
using TutorCrm.Application.DTOs.Subject;
using TutorCrm.Application.Validators;
using TutorCrm.Domain.Enums;
using static TutorCrm.UnitTests.Helpers.TestHelpers;

namespace TutorCrm.UnitTests.Validators;

public class StudentValidatorTests
{
    private readonly CreateStudentDtoValidator _validator = new();

    private static CreateStudentDto Valid() => new()
    {
        FullName = "Олена Коваленко",
        Email = "olena@example.com",
        Phone = "+380501112233",
        DiscountPercent = 10
    };

    [Fact]
    public void ValidDto_HasNoErrors()
    {
        var result = _validator.TestValidate(Valid());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void EmptyFullName_HasError(string? name)
    {
        var dto = Valid();
        dto.FullName = name!;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.FullName);
    }

    [Fact]
    public void TooLongFullName_HasError()
    {
        var dto = Valid();
        dto.FullName = new string('a', 101);

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.FullName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("user@")]
    [InlineData("@example.com")]
    public void InvalidEmail_HasError(string email)
    {
        var dto = Valid();
        dto.Email = email;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Theory]
    [InlineData("+380501112233")]
    [InlineData("0501112233")]
    [InlineData("+38 (050) 111-22-33")]
    public void ValidPhone_HasNoError(string phone)
    {
        var dto = Valid();
        dto.Phone = phone;

        _validator.TestValidate(dto).ShouldNotHaveValidationErrorFor(x => x.Phone);
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("phone-number")]
    [InlineData("+38050abc2233")]
    [InlineData("+3805011122334455667788")]
    public void InvalidPhone_HasError(string phone)
    {
        var dto = Valid();
        dto.Phone = phone;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Phone);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100.01)]
    public void DiscountOutOfRange_HasError(decimal discount)
    {
        var dto = Valid();
        dto.DiscountPercent = discount;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.DiscountPercent);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void DiscountOnBoundary_IsValid(decimal discount)
    {
        var dto = Valid();
        dto.DiscountPercent = discount;

        _validator.TestValidate(dto).ShouldNotHaveValidationErrorFor(x => x.DiscountPercent);
    }

    [Fact]
    public void UpdateValidator_EmptyId_HasError_AndIncludesCreateRules()
    {
        var dto = new UpdateStudentDto { Id = Guid.Empty, FullName = "", Email = "bad", Phone = "+380501112233" };

        var result = new UpdateStudentDtoValidator().TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.Id);
        result.ShouldHaveValidationErrorFor(x => x.FullName);
        result.ShouldHaveValidationErrorFor(x => x.Email);
    }
}

public class SubjectValidatorTests
{
    private readonly CreateSubjectDtoValidator _validator = new();

    [Fact]
    public void ValidDto_HasNoErrors()
    {
        var dto = new CreateSubjectDto { Name = "Хімія", HourlyRate = 300 };

        _validator.TestValidate(dto).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void EmptyName_HasError()
    {
        _validator.TestValidate(new CreateSubjectDto { Name = "", HourlyRate = 300 })
            .ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    [InlineData(100_000.01)]
    public void InvalidRate_HasError(decimal rate)
    {
        _validator.TestValidate(new CreateSubjectDto { Name = "Хімія", HourlyRate = rate })
            .ShouldHaveValidationErrorFor(x => x.HourlyRate);
    }
}

public class LessonValidatorTests
{
    private readonly CreateLessonDtoValidator _validator = new(Options.Create(DefaultOptions()), Clock());

    private static CreateLessonDto Valid() => new()
    {
        StudentId = Guid.NewGuid(),
        SubjectId = Guid.NewGuid(),
        StartTime = Now.AddDays(1),
        DurationMinutes = 60
    };

    [Fact]
    public void ValidDto_HasNoErrors()
    {
        _validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void StartInPast_HasError()
    {
        var dto = Valid();
        dto.StartTime = Now.AddMinutes(-1);

        _validator.TestValidate(dto)
            .ShouldHaveValidationErrorFor(x => x.StartTime)
            .WithErrorMessage("Не можна запланувати заняття в минулому.");
    }

    [Fact]
    public void StartExactlyNow_HasError()
    {
        var dto = Valid();
        dto.StartTime = Now;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.StartTime);
    }

    [Fact]
    public void StartOneMinuteInFuture_IsValid()
    {
        var dto = Valid();
        dto.StartTime = Now.AddMinutes(1);

        _validator.TestValidate(dto).ShouldNotHaveValidationErrorFor(x => x.StartTime);
    }

    [Fact]
    public void DefaultStartTime_HasRequiredErrorOnly()
    {
        var dto = Valid();
        dto.StartTime = default;

        var result = _validator.TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.StartTime).WithErrorMessage("Вкажіть дату й час початку.");
        Assert.Single(result.Errors);
    }

    [Theory]
    [InlineData(29)]
    [InlineData(181)]
    [InlineData(0)]
    [InlineData(-60)]
    public void DurationOutOfRange_HasError(int minutes)
    {
        var dto = Valid();
        dto.DurationMinutes = minutes;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.DurationMinutes);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(180)]
    public void DurationOnBoundary_IsValid(int minutes)
    {
        var dto = Valid();
        dto.DurationMinutes = minutes;

        _validator.TestValidate(dto).ShouldNotHaveValidationErrorFor(x => x.DurationMinutes);
    }

    [Fact]
    public void DurationLimits_ComeFromOptions()
    {
        // Arrange
        var options = DefaultOptions();
        options.MinLessonDurationMinutes = 45;
        options.MaxLessonDurationMinutes = 90;
        var validator = new CreateLessonDtoValidator(Options.Create(options), Clock());
        var dto = Valid();
        dto.DurationMinutes = 30;

        // Act
        var result = validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.DurationMinutes).WithErrorMessage("Тривалість має бути від 45 до 90 хв.");
    }

    [Fact]
    public void EmptyStudentAndSubject_HaveErrors()
    {
        var dto = Valid();
        dto.StudentId = Guid.Empty;
        dto.SubjectId = Guid.Empty;

        var result = _validator.TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.StudentId);
        result.ShouldHaveValidationErrorFor(x => x.SubjectId);
    }

    [Fact]
    public void UpdateValidator_AllowsPastStartTime()
    {
        var dto = new UpdateLessonDto
        {
            Id = Guid.NewGuid(), StudentId = Guid.NewGuid(), SubjectId = Guid.NewGuid(),
            StartTime = Now.AddDays(-7), DurationMinutes = 60, Status = LessonStatus.Completed
        };

        new UpdateLessonDtoValidator(Options.Create(DefaultOptions())).TestValidate(dto).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void UpdateValidator_UnknownStatus_HasError()
    {
        var dto = new UpdateLessonDto
        {
            Id = Guid.NewGuid(), StudentId = Guid.NewGuid(), SubjectId = Guid.NewGuid(),
            StartTime = Now.AddDays(1), DurationMinutes = 60, Status = (LessonStatus)42
        };

        new UpdateLessonDtoValidator(Options.Create(DefaultOptions())).TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Status);
    }
}

public class PaymentValidatorTests
{
    private readonly CreatePaymentDtoValidator _validator = new();

    private static CreatePaymentDto Valid() => new()
    {
        StudentId = Guid.NewGuid(),
        Amount = 500,
        PaymentDate = Now.Date,
        Method = PaymentMethod.Card
    };

    [Fact]
    public void ValidDto_HasNoErrors()
    {
        _validator.TestValidate(Valid()).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.01)]
    [InlineData(-500)]
    public void NonPositiveAmount_HasError(decimal amount)
    {
        var dto = Valid();
        dto.Amount = amount;

        _validator.TestValidate(dto)
            .ShouldHaveValidationErrorFor(x => x.Amount)
            .WithErrorMessage("Сума оплати має бути більшою за 0.");
    }

    [Fact]
    public void SmallestPositiveAmount_IsValid()
    {
        var dto = Valid();
        dto.Amount = 0.01m;

        _validator.TestValidate(dto).ShouldNotHaveValidationErrorFor(x => x.Amount);
    }

    [Fact]
    public void TooLargeAmount_HasError()
    {
        var dto = Valid();
        dto.Amount = CreatePaymentDtoValidator.MaxAmount + 0.01m;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Amount);
    }

    [Fact]
    public void UnknownMethod_HasError()
    {
        var dto = Valid();
        dto.Method = (PaymentMethod)99;

        _validator.TestValidate(dto).ShouldHaveValidationErrorFor(x => x.Method);
    }

    [Fact]
    public void MissingStudentAndDate_HaveErrors()
    {
        var dto = Valid();
        dto.StudentId = Guid.Empty;
        dto.PaymentDate = default;

        var result = _validator.TestValidate(dto);

        result.ShouldHaveValidationErrorFor(x => x.StudentId);
        result.ShouldHaveValidationErrorFor(x => x.PaymentDate);
    }
}
