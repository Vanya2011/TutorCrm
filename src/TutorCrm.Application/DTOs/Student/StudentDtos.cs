namespace TutorCrm.Application.DTOs.Student;

public class CreateStudentDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Grade { get; set; }
    public string? ParentContact { get; set; }
    public string? Notes { get; set; }
    public decimal DiscountPercent { get; set; }
}

public class UpdateStudentDto : CreateStudentDto
{
    public Guid Id { get; set; }
}

public class StudentResponseDto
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
}
