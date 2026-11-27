using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using TutorCrm.Application.DTOs.Lesson;
using TutorCrm.Application.DTOs.Student;
using TutorCrm.Application.Mapping;
using TutorCrm.Domain.Entities;
using static TutorCrm.UnitTests.Helpers.TestHelpers;

namespace TutorCrm.UnitTests.Mapping;

public class MappingProfileTests
{
    [Fact]
    public void Configuration_IsValid()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>(), NullLoggerFactory.Instance);

        config.AssertConfigurationIsValid();
    }

    [Fact]
    public void CreateStudentDto_ToStudent_TrimsAndReplacesNullsWithEmpty()
    {
        // Arrange
        var dto = new CreateStudentDto { FullName = "  Іван  ", Email = " ivan@example.com ", Phone = " +380501234567 ", Grade = null, Notes = null };

        // Act
        var student = CreateMapper().Map<Student>(dto);

        // Assert
        Assert.Equal("Іван", student.FullName);
        Assert.Equal("ivan@example.com", student.Email);
        Assert.Equal("+380501234567", student.Phone);
        Assert.Equal(string.Empty, student.Grade);
        Assert.Equal(string.Empty, student.Notes);
    }

    [Fact]
    public void Lesson_ToResponse_FlattensNamesAndEndTime()
    {
        // Arrange
        var lesson = Lesson(Now, duration: 90);
        lesson.Student = Student(name: "Олена");
        lesson.Subject = Subject(name: "Фізика");

        // Act
        var dto = CreateMapper().Map<LessonResponseDto>(lesson);

        // Assert
        Assert.Equal("Олена", dto.StudentName);
        Assert.Equal("Фізика", dto.SubjectName);
        Assert.Equal(Now.AddMinutes(90), dto.EndTime);
    }

    [Fact]
    public void Lesson_WithoutNavigations_MapsEmptyNames()
    {
        var dto = CreateMapper().Map<LessonResponseDto>(Lesson(Now));

        Assert.Equal(string.Empty, dto.StudentName);
        Assert.Equal(string.Empty, dto.SubjectName);
    }
}
