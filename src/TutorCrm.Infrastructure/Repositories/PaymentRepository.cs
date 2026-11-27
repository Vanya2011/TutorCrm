using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Interfaces;
using TutorCrm.Infrastructure.Data;

namespace TutorCrm.Infrastructure.Repositories;

public class PaymentRepository : IPaymentRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<PaymentRepository> _logger;

    public PaymentRepository(ApplicationDbContext context, ILogger<PaymentRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    private IQueryable<Payment> WithStudent() => _context.Payments.AsNoTracking().Include(p => p.Student);

    public async Task<IReadOnlyList<Payment>> GetAllAsync()
    {
        _logger.LogDebug("Getting all payments");
        return await WithStudent().OrderByDescending(p => p.PaymentDate).ToListAsync();
    }

    public async Task<Payment?> GetByIdAsync(Guid id)
    {
        _logger.LogDebug("Getting payment {PaymentId}", id);
        return await WithStudent().FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Payment> AddAsync(Payment payment)
    {
        _logger.LogDebug("Adding payment {PaymentId}", payment.Id);
        _context.Payments.Add(payment);
        await _context.SaveChangesAsync();
        return payment;
    }

    public async Task<bool> UpdateAsync(Payment payment)
    {
        _logger.LogDebug("Updating payment {PaymentId}", payment.Id);
        var tracked = await _context.Payments.FindAsync(payment.Id);
        if (tracked is null) return false;

        _context.Entry(tracked).CurrentValues.SetValues(payment);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        _logger.LogDebug("Deleting payment {PaymentId}", id);
        var tracked = await _context.Payments.FindAsync(id);
        if (tracked is null) return false;

        _context.Payments.Remove(tracked);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<IReadOnlyList<Payment>> GetByStudentIdAsync(Guid studentId)
    {
        _logger.LogDebug("Getting payments of student {StudentId}", studentId);
        return await WithStudent().Where(p => p.StudentId == studentId).OrderByDescending(p => p.PaymentDate).ToListAsync();
    }

    public async Task<IReadOnlyList<Payment>> GetBetweenAsync(DateTime from, DateTime to)
    {
        _logger.LogDebug("Getting payments between {From} and {To}", from, to);
        return await WithStudent().Where(p => p.PaymentDate >= from && p.PaymentDate < to).OrderBy(p => p.PaymentDate).ToListAsync();
    }
}
