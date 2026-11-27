using TutorCrm.Domain.Entities;

namespace TutorCrm.Domain.Interfaces;

public interface IStudentRepository
{
    Task<IReadOnlyList<Student>> GetAllAsync();
    Task<Student?> GetByIdAsync(Guid id);
    Task<Student> AddAsync(Student student);
    Task<bool> UpdateAsync(Student student);
    Task<bool> DeleteAsync(Guid id);
    Task<bool> EmailExistsAsync(string email, Guid? excludeId = null);
    Task<IReadOnlyList<Student>> GetAllWithFinancesAsync();
    Task<Student?> GetByIdWithFinancesAsync(Guid id);
}
