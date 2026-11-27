using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Interfaces;
using TutorCrm.Infrastructure.Data;

namespace TutorCrm.Infrastructure.Repositories;

public class LessonRepository : ILessonRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<LessonRepository> _logger;

    public LessonRepository(ApplicationDbContext context, ILogger<LessonRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    private IQueryable<Lesson> WithDetails() =>
        _context.Lessons.AsNoTracking().Include(l => l.Student).Include(l => l.Subject);

    public async Task<IReadOnlyList<Lesson>> GetAllAsync()
    {
        _logger.LogDebug("Getting all lessons");
        return await WithDetails().OrderByDescending(l => l.StartTime).ToListAsync();
    }

    public async Task<Lesson?> GetByIdAsync(Guid id)
    {
        _logger.LogDebug("Getting lesson {LessonId}", id);
        return await WithDetails().FirstOrDefaultAsync(l => l.Id == id);
    }

    public async Task<Lesson> AddAsync(Lesson lesson)
    {
        _logger.LogDebug("Adding lesson {LessonId}", lesson.Id);
        _context.Lessons.Add(lesson);
        await _context.SaveChangesAsync();
        return lesson;
    }

    public async Task<bool> UpdateAsync(Lesson lesson)
    {
        _logger.LogDebug("Updating lesson {LessonId}", lesson.Id);
        var tracked = await _context.Lessons.FindAsync(lesson.Id);
        if (tracked is null) return false;

        // SetValues copies scalar properties only, so the detached Student/Subject navigations are not re-attached.
        _context.Entry(tracked).CurrentValues.SetValues(lesson);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        _logger.LogDebug("Deleting lesson {LessonId}", id);
        var tracked = await _context.Lessons.FindAsync(id);
        if (tracked is null) return false;

        _context.Lessons.Remove(tracked);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<IReadOnlyList<Lesson>> GetByStudentIdAsync(Guid studentId)
    {
        _logger.LogDebug("Getting lessons of student {StudentId}", studentId);
        return await WithDetails().Where(l => l.StudentId == studentId).OrderByDescending(l => l.StartTime).ToListAsync();
    }

    public async Task<IReadOnlyList<Lesson>> GetStartingBetweenAsync(DateTime from, DateTime to)
    {
        _logger.LogDebug("Getting lessons starting between {From} and {To}", from, to);
        return await WithDetails().Where(l => l.StartTime >= from && l.StartTime < to).OrderBy(l => l.StartTime).ToListAsync();
    }
}
