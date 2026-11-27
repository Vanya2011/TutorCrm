namespace TutorCrm.Application.DTOs.Subject;

public class CreateSubjectDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal HourlyRate { get; set; }
}

public class UpdateSubjectDto : CreateSubjectDto
{
    public Guid Id { get; set; }
}

public class SubjectResponseDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal HourlyRate { get; set; }
}
