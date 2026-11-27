using TutorCrm.Domain.Entities;

namespace TutorCrm.Domain.Interfaces;

public interface ILessonRepository
{
    Task<IReadOnlyList<Lesson>> GetAllAsync();
    Task<Lesson?> GetByIdAsync(Guid id);
    Task<Lesson> AddAsync(Lesson lesson);
    Task<bool> UpdateAsync(Lesson lesson);
    Task<bool> DeleteAsync(Guid id);
    Task<IReadOnlyList<Lesson>> GetByStudentIdAsync(Guid studentId);

    /// <summary>Returns lessons whose start time is in the [from, to) interval.</summary>
    Task<IReadOnlyList<Lesson>> GetStartingBetweenAsync(DateTime from, DateTime to);
}
