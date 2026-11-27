namespace TutorCrm.Application.Options;

public class TutoringOptions
{
    public const string SectionName = "Tutoring";

    public int MinLessonDurationMinutes { get; set; } = 30;
    public int MaxLessonDurationMinutes { get; set; } = 180;
    public bool ChargeForMissedLessons { get; set; } = true;

    /// <summary>A student whose balance is below this value is considered a debtor.</summary>
    public decimal DebtThreshold { get; set; } = 0m;
}
