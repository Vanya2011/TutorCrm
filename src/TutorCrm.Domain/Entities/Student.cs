namespace TutorCrm.Domain.Entities;

public class Student
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Grade { get; set; } = string.Empty;
    public string ParentContact { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public decimal DiscountPercent { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
