using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TutorCrm.Application.DTOs.Payment;
using TutorCrm.Application.DTOs.Subject;
using TutorCrm.Application.Services;
using TutorCrm.Application.Validators;
using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Enums;
using TutorCrm.Domain.Interfaces;
using static TutorCrm.UnitTests.Helpers.TestHelpers;

namespace TutorCrm.UnitTests.Services;

public class SubjectServiceTests
{
    private readonly Mock<ISubjectRepository> _repository = new();

    public SubjectServiceTests()
    {
        _repository.Setup(r => r.AddAsync(It.IsAny<Subject>())).ReturnsAsync((Subject s) => s);
        _repository.Setup(r => r.UpdateAsync(It.IsAny<Subject>())).ReturnsAsync(true);
    }

    private SubjectService CreateService() => new(
        _repository.Object, CreateMapper(), new CreateSubjectDtoValidator(), new UpdateSubjectDtoValidator(),
        NullLogger<SubjectService>.Instance);

    [Fact]
    public async Task CreateAsync_Valid_AddsSubject()
    {
        var result = await CreateService().CreateAsync(new CreateSubjectDto { Name = " Хімія ", HourlyRate = 300 });

        Assert.Equal("Хімія", result.Name);
        _repository.Verify(r => r.AddAsync(It.Is<Subject>(s => s.Id != Guid.Empty && s.HourlyRate == 300)), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ZeroRate_Throws()
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            CreateService().CreateAsync(new CreateSubjectDto { Name = "Хімія", HourlyRate = 0 }));

        Assert.Contains(ex.Errors, e => e.PropertyName == nameof(CreateSubjectDto.HourlyRate));
    }

    [Fact]
    public async Task CreateAsync_DuplicateName_Throws()
    {
        _repository.Setup(r => r.NameExistsAsync("Хімія", null)).ReturnsAsync(true);

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            CreateService().CreateAsync(new CreateSubjectDto { Name = "Хімія", HourlyRate = 300 }));

        Assert.Equal(SubjectService.DuplicateNameMessage, Assert.Single(ex.Errors).ErrorMessage);
    }

    [Fact]
    public async Task UpdateAsync_NotFound_ReturnsFalse()
    {
        var dto = new UpdateSubjectDto { Id = Guid.NewGuid(), Name = "Хімія", HourlyRate = 300 };

        Assert.False(await CreateService().UpdateAsync(dto));
    }

    [Fact]
    public async Task UpdateAsync_Valid_UpdatesRate()
    {
        var existing = Subject(rate: 300);
        _repository.Setup(r => r.GetByIdAsync(existing.Id)).ReturnsAsync(existing);

        var result = await CreateService().UpdateAsync(new UpdateSubjectDto { Id = existing.Id, Name = existing.Name, HourlyRate = 350 });

        Assert.True(result);
        _repository.Verify(r => r.UpdateAsync(It.Is<Subject>(s => s.HourlyRate == 350)), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_SubjectWithLessons_ThrowsAndDoesNotDelete()
    {
        var id = Guid.NewGuid();
        _repository.Setup(r => r.HasLessonsAsync(id)).ReturnsAsync(true);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => CreateService().DeleteAsync(id));

        Assert.Equal(SubjectService.HasLessonsMessage, Assert.Single(ex.Errors).ErrorMessage);
        _repository.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_SubjectWithoutLessons_Deletes()
    {
        var id = Guid.NewGuid();
        _repository.Setup(r => r.DeleteAsync(id)).ReturnsAsync(true);

        Assert.True(await CreateService().DeleteAsync(id));
    }
}

public class PaymentServiceTests
{
    private readonly Mock<IPaymentRepository> _payments = new();
    private readonly Mock<IStudentRepository> _students = new();
    private readonly Student _student = Student();

    public PaymentServiceTests()
    {
        _students.Setup(r => r.GetByIdAsync(_student.Id)).ReturnsAsync(_student);
        _payments.Setup(r => r.AddAsync(It.IsAny<Payment>())).ReturnsAsync((Payment p) => p);
        _payments.Setup(r => r.UpdateAsync(It.IsAny<Payment>())).ReturnsAsync(true);
    }

    private PaymentService CreateService() => new(
        _payments.Object, _students.Object, CreateMapper(), new CreatePaymentDtoValidator(), new UpdatePaymentDtoValidator(),
        NullLogger<PaymentService>.Instance);

    private CreatePaymentDto ValidDto(decimal amount = 800) => new()
    {
        StudentId = _student.Id,
        Amount = amount,
        PaymentDate = Now.Date,
        Method = PaymentMethod.Transfer,
        Comment = null
    };

    [Fact]
    public async Task CreateAsync_Valid_AddsPayment()
    {
        // Act
        var result = await CreateService().CreateAsync(ValidDto());

        // Assert
        _payments.Verify(r => r.AddAsync(It.Is<Payment>(p =>
            p.Id != Guid.Empty && p.Amount == 800 && p.Method == PaymentMethod.Transfer && p.Comment == string.Empty)), Times.Once);
        Assert.Equal(_student.FullName, result.StudentName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-1000)]
    public async Task CreateAsync_NonPositiveAmount_ThrowsAndDoesNotSave(decimal amount)
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() => CreateService().CreateAsync(ValidDto(amount)));

        Assert.Contains(ex.Errors, e => e.PropertyName == nameof(CreatePaymentDto.Amount));
        _payments.Verify(r => r.AddAsync(It.IsAny<Payment>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_UnknownStudent_Throws()
    {
        var dto = ValidDto();
        dto.StudentId = Guid.NewGuid();

        var ex = await Assert.ThrowsAsync<ValidationException>(() => CreateService().CreateAsync(dto));

        Assert.Equal(nameof(CreatePaymentDto.StudentId), Assert.Single(ex.Errors).PropertyName);
    }

    [Fact]
    public async Task UpdateAsync_NotFound_ReturnsFalse()
    {
        var dto = new UpdatePaymentDto { Id = Guid.NewGuid(), StudentId = _student.Id, Amount = 100, PaymentDate = Now };

        Assert.False(await CreateService().UpdateAsync(dto));
    }

    [Fact]
    public async Task UpdateAsync_Valid_UpdatesAmount()
    {
        var existing = Payment(500);
        existing.StudentId = _student.Id;
        _payments.Setup(r => r.GetByIdAsync(existing.Id)).ReturnsAsync(existing);
        var dto = new UpdatePaymentDto { Id = existing.Id, StudentId = _student.Id, Amount = 650, PaymentDate = Now, Method = PaymentMethod.Card };

        Assert.True(await CreateService().UpdateAsync(dto));
        _payments.Verify(r => r.UpdateAsync(It.Is<Payment>(p => p.Id == existing.Id && p.Amount == 650 && p.Method == PaymentMethod.Card)), Times.Once);
    }

    [Fact]
    public async Task GetByStudentIdAsync_MapsPayments()
    {
        _payments.Setup(r => r.GetByStudentIdAsync(_student.Id)).ReturnsAsync([Payment(100), Payment(200)]);

        var result = await CreateService().GetByStudentIdAsync(_student.Id);

        Assert.Equal(300m, result.Sum(p => p.Amount));
    }
}
