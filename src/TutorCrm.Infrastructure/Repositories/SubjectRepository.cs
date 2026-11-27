using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Interfaces;
using TutorCrm.Infrastructure.Data;

namespace TutorCrm.Infrastructure.Repositories;

public class SubjectRepository : ISubjectRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<SubjectRepository> _logger;

    public SubjectRepository(ApplicationDbContext context, ILogger<SubjectRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Subject>> GetAllAsync()
    {
        _logger.LogDebug("Getting all subjects");
        return await _context.Subjects.AsNoTracking().OrderBy(s => s.Name).ToListAsync();
    }

    public async Task<Subject?> GetByIdAsync(Guid id)
    {
        _logger.LogDebug("Getting subject {SubjectId}", id);
        return await _context.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<Subject> AddAsync(Subject subject)
    {
        _logger.LogDebug("Adding subject {SubjectId}", subject.Id);
        _context.Subjects.Add(subject);
        await _context.SaveChangesAsync();
        return subject;
    }

    public async Task<bool> UpdateAsync(Subject subject)
    {
        _logger.LogDebug("Updating subject {SubjectId}", subject.Id);
        var tracked = await _context.Subjects.FindAsync(subject.Id);
        if (tracked is null) return false;

        _context.Entry(tracked).CurrentValues.SetValues(subject);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        _logger.LogDebug("Deleting subject {SubjectId}", id);
        var tracked = await _context.Subjects.FindAsync(id);
        if (tracked is null) return false;

        _context.Subjects.Remove(tracked);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> NameExistsAsync(string name, Guid? excludeId = null)
    {
        _logger.LogDebug("Checking whether subject name exists");
        var normalized = name.Trim().ToLower();
        return await _context.Subjects.AnyAsync(s => s.Name.ToLower() == normalized && (excludeId == null || s.Id != excludeId.Value));
    }

    public async Task<bool> HasLessonsAsync(Guid id)
    {
        _logger.LogDebug("Checking whether subject {SubjectId} has lessons", id);
        return await _context.Lessons.AnyAsync(l => l.SubjectId == id);
    }
}
