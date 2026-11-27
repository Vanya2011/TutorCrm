using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TutorCrm.Application.DTOs.Student;
using TutorCrm.Application.Services;
using TutorCrm.Application.Validators;
using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Interfaces;
using static TutorCrm.UnitTests.Helpers.TestHelpers;

namespace TutorCrm.UnitTests.Services;

public class StudentServiceTests
{
    private readonly Mock<IStudentRepository> _repository = new();

    public StudentServiceTests()
    {
        _repository.Setup(r => r.AddAsync(It.IsAny<Student>())).ReturnsAsync((Student s) => s);
        _repository.Setup(r => r.UpdateAsync(It.IsAny<Student>())).ReturnsAsync(true);
    }

    private StudentService CreateService() => new(
        _repository.Object,
        CreateMapper(),
        new CreateStudentDtoValidator(),
        new UpdateStudentDtoValidator(),
        Clock(),
        NullLogger<StudentService>.Instance);

    private static CreateStudentDto ValidDto() => new()
    {
        FullName = " Олена Коваленко ",
        Email = "olena@example.com",
        Phone = "+380501112233",
        Grade = "9 клас",
        DiscountPercent = 5
    };

    [Fact]
    public async Task GetAllAsync_MapsAllStudents()
    {
        _repository.Setup(r => r.GetAllAsync()).ReturnsAsync([Student(name: "А"), Student(name: "Б")]);

        var result = await CreateService().GetAllAsync();

        Assert.Equal(["А", "Б"], result.Select(s => s.FullName));
    }

    [Fact]
    public async Task GetByIdAsync_NotFound_ReturnsNull()
    {
        Assert.Null(await CreateService().GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task CreateAsync_Valid_AddsStudentWithIdAndCreationTime()
    {
        // Arrange
        var service = CreateService();

        // Act
        var result = await service.CreateAsync(ValidDto());

        // Assert
        _repository.Verify(r => r.AddAsync(It.Is<Student>(s =>
            s.Id != Guid.Empty &&
            s.FullName == "Олена Коваленко" &&
            s.CreatedAt == Now &&
            s.DiscountPercent == 5)), Times.Once);
        Assert.Equal("Олена Коваленко", result.FullName);
    }

    [Fact]
    public async Task CreateAsync_InvalidEmail_ThrowsAndDoesNotSave()
    {
        var dto = ValidDto();
        dto.Email = "wrong";

        var ex = await Assert.ThrowsAsync<ValidationException>(() => CreateService().CreateAsync(dto));

        Assert.Contains(ex.Errors, e => e.PropertyName == nameof(CreateStudentDto.Email));
        _repository.Verify(r => r.AddAsync(It.IsAny<Student>()), Times.Never);
        _repository.Verify(r => r.EmailExistsAsync(It.IsAny<string>(), It.IsAny<Guid?>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_EmptyRequiredFields_ReportsAllErrors()
    {
        var dto = new CreateStudentDto { FullName = "", Email = "", Phone = "" };

        var ex = await Assert.ThrowsAsync<ValidationException>(() => CreateService().CreateAsync(dto));

        var properties = ex.Errors.Select(e => e.PropertyName).ToHashSet();
        Assert.Contains(nameof(CreateStudentDto.FullName), properties);
        Assert.Contains(nameof(CreateStudentDto.Email), properties);
        Assert.Contains(nameof(CreateStudentDto.Phone), properties);
    }

    [Fact]
    public async Task CreateAsync_DuplicateEmail_Throws()
    {
        _repository.Setup(r => r.EmailExistsAsync("olena@example.com", null)).ReturnsAsync(true);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => CreateService().CreateAsync(ValidDto()));

        var error = Assert.Single(ex.Errors);
        Assert.Equal(nameof(CreateStudentDto.Email), error.PropertyName);
        Assert.Equal(StudentService.DuplicateEmailMessage, error.ErrorMessage);
    }

    [Fact]
    public async Task UpdateAsync_NotFound_ReturnsFalse()
    {
        var dto = new UpdateStudentDto { Id = Guid.NewGuid(), FullName = "Іван", Email = "ivan@example.com", Phone = "+380501234567" };

        Assert.False(await CreateService().UpdateAsync(dto));
        _repository.Verify(r => r.UpdateAsync(It.IsAny<Student>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ChecksEmailUniquenessExcludingItself()
    {
        // Arrange
        var existing = Student();
        _repository.Setup(r => r.GetByIdAsync(existing.Id)).ReturnsAsync(existing);
        var dto = new UpdateStudentDto { Id = existing.Id, FullName = "Нове Ім'я", Email = existing.Email, Phone = "+380501234567" };

        // Act
        var result = await CreateService().UpdateAsync(dto);

        // Assert
        Assert.True(result);
        _repository.Verify(r => r.EmailExistsAsync(existing.Email, existing.Id), Times.Once);
        _repository.Verify(r => r.UpdateAsync(It.Is<Student>(s => s.Id == existing.Id && s.FullName == "Нове Ім'я")), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_EmailOfAnotherStudent_Throws()
    {
        var existing = Student();
        _repository.Setup(r => r.GetByIdAsync(existing.Id)).ReturnsAsync(existing);
        _repository.Setup(r => r.EmailExistsAsync("taken@example.com", existing.Id)).ReturnsAsync(true);
        var dto = new UpdateStudentDto { Id = existing.Id, FullName = "Іван", Email = "taken@example.com", Phone = "+380501234567" };

        await Assert.ThrowsAsync<ValidationException>(() => CreateService().UpdateAsync(dto));
        _repository.Verify(r => r.UpdateAsync(It.IsAny<Student>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_KeepsCreationDate()
    {
        var existing = Student();
        existing.CreatedAt = new DateTime(2026, 9, 1);
        _repository.Setup(r => r.GetByIdAsync(existing.Id)).ReturnsAsync(existing);
        var dto = new UpdateStudentDto { Id = existing.Id, FullName = "Іван", Email = existing.Email, Phone = "+380501234567" };

        await CreateService().UpdateAsync(dto);

        _repository.Verify(r => r.UpdateAsync(It.Is<Student>(s => s.CreatedAt == new DateTime(2026, 9, 1))), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DeleteAsync_ReturnsRepositoryResult(bool repositoryResult)
    {
        var id = Guid.NewGuid();
        _repository.Setup(r => r.DeleteAsync(id)).ReturnsAsync(repositoryResult);

        Assert.Equal(repositoryResult, await CreateService().DeleteAsync(id));
    }
}
