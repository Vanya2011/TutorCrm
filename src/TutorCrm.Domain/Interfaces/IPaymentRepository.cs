using TutorCrm.Domain.Entities;

namespace TutorCrm.Domain.Interfaces;

public interface IPaymentRepository
{
    Task<IReadOnlyList<Payment>> GetAllAsync();
    Task<Payment?> GetByIdAsync(Guid id);
    Task<Payment> AddAsync(Payment payment);
    Task<bool> UpdateAsync(Payment payment);
    Task<bool> DeleteAsync(Guid id);
    Task<IReadOnlyList<Payment>> GetByStudentIdAsync(Guid studentId);

    /// <summary>Returns payments whose date is in the [from, to) interval.</summary>
    Task<IReadOnlyList<Payment>> GetBetweenAsync(DateTime from, DateTime to);
}
