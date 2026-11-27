using TutorCrm.Domain.Enums;

namespace TutorCrm.Application.DTOs.Lesson;

public class CreateLessonDto
{
    public Guid StudentId { get; set; }
    public Guid SubjectId { get; set; }
    public DateTime StartTime { get; set; }
    public int DurationMinutes { get; set; } = 60;
    public string? Notes { get; set; }
}

public class UpdateLessonDto : CreateLessonDto
{
    public Guid Id { get; set; }
    public LessonStatus Status { get; set; } = LessonStatus.Scheduled;
}

public class LessonResponseDto
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public Guid SubjectId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int DurationMinutes { get; set; }
    public LessonStatus Status { get; set; }
    public string Notes { get; set; } = string.Empty;
    public decimal Price { get; set; }
}
