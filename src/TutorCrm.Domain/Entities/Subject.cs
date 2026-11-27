namespace TutorCrm.Domain.Entities;

public class Subject
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal HourlyRate { get; set; }

    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
}
