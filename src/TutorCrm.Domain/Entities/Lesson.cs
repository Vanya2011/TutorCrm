using TutorCrm.Domain.Enums;

namespace TutorCrm.Domain.Entities;

public class Lesson
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Student? Student { get; set; }
    public Guid SubjectId { get; set; }
    public Subject? Subject { get; set; }
    public DateTime StartTime { get; set; }
    public int DurationMinutes { get; set; }
    public LessonStatus Status { get; set; } = LessonStatus.Scheduled;
    public string Notes { get; set; } = string.Empty;
    public decimal Price { get; set; }

    public DateTime EndTime => StartTime.AddMinutes(DurationMinutes);
}
