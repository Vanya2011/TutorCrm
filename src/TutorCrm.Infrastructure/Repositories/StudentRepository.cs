using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Interfaces;
using TutorCrm.Infrastructure.Data;

namespace TutorCrm.Infrastructure.Repositories;

public class StudentRepository : IStudentRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<StudentRepository> _logger;

    public StudentRepository(ApplicationDbContext context, ILogger<StudentRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Student>> GetAllAsync()
    {
        _logger.LogDebug("Getting all students");
        return await _context.Students.AsNoTracking().OrderBy(s => s.FullName).ToListAsync();
    }

    public async Task<Student?> GetByIdAsync(Guid id)
    {
        _logger.LogDebug("Getting student {StudentId}", id);
        return await _context.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<Student> AddAsync(Student student)
    {
        _logger.LogDebug("Adding student {StudentId}", student.Id);
        _context.Students.Add(student);
        await _context.SaveChangesAsync();
        return student;
    }

    public async Task<bool> UpdateAsync(Student student)
    {
        _logger.LogDebug("Updating student {StudentId}", student.Id);
        var tracked = await _context.Students.FindAsync(student.Id);
        if (tracked is null) return false;

        _context.Entry(tracked).CurrentValues.SetValues(student);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        _logger.LogDebug("Deleting student {StudentId}", id);
        var tracked = await _context.Students.FindAsync(id);
        if (tracked is null) return false;

        _context.Students.Remove(tracked);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> EmailExistsAsync(string email, Guid? excludeId = null)
    {
        _logger.LogDebug("Checking whether email exists");
        var normalized = email.Trim().ToLower();
        return await _context.Students.AnyAsync(s => s.Email.ToLower() == normalized && (excludeId == null || s.Id != excludeId.Value));
    }

    public async Task<IReadOnlyList<Student>> GetAllWithFinancesAsync()
    {
        _logger.LogDebug("Getting all students with lessons and payments");
        return await _context.Students.AsNoTracking()
            .Include(s => s.Lessons)
            .Include(s => s.Payments)
            .AsSplitQuery()
            .ToListAsync();
    }

    public async Task<Student?> GetByIdWithFinancesAsync(Guid id)
    {
        _logger.LogDebug("Getting student {StudentId} with lessons and payments", id);
        return await _context.Students.AsNoTracking()
            .Include(s => s.Lessons)
            .Include(s => s.Payments)
            .AsSplitQuery()
            .FirstOrDefaultAsync(s => s.Id == id);
    }
}
