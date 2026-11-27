using AutoMapper;
using FluentValidation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorCrm.Application.Common;
using TutorCrm.Application.DTOs.Lesson;
using TutorCrm.Application.Interfaces;
using TutorCrm.Application.Options;
using TutorCrm.Application.Rules;
using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Enums;
using TutorCrm.Domain.Interfaces;

namespace TutorCrm.Application.Services;

public class LessonService : ILessonService
{
    public const string StudentNotFoundMessage = "Учня не знайдено.";
    public const string SubjectNotFoundMessage = "Предмет не знайдено.";
    public const string MovedToPastMessage = "Не можна перенести заняття в минуле.";
    public const string OverlapMessagePrefix = "Заняття перетинається з іншим заняттям";

    private readonly ILessonRepository _lessonRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly ISubjectRepository _subjectRepository;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateLessonDto> _createValidator;
    private readonly IValidator<UpdateLessonDto> _updateValidator;
    private readonly IOptionsMonitor<TutoringOptions> _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<LessonService> _logger;

    public LessonService(
        ILessonRepository lessonRepository,
        IStudentRepository studentRepository,
        ISubjectRepository subjectRepository,
        IMapper mapper,
        IValidator<CreateLessonDto> createValidator,
        IValidator<UpdateLessonDto> updateValidator,
        IOptionsMonitor<TutoringOptions> options,
        TimeProvider timeProvider,
        ILogger<LessonService> logger)
    {
        _lessonRepository = lessonRepository;
        _studentRepository = studentRepository;
        _subjectRepository = subjectRepository;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<LessonResponseDto>> GetAllAsync()
    {
        var lessons = await _lessonRepository.GetAllAsync();
        return _mapper.Map<List<LessonResponseDto>>(lessons);
    }

    public async Task<LessonResponseDto?> GetByIdAsync(Guid id)
    {
        var lesson = await _lessonRepository.GetByIdAsync(id);
        return lesson is null ? null : _mapper.Map<LessonResponseDto>(lesson);
    }

    public async Task<IReadOnlyList<LessonResponseDto>> GetByStudentIdAsync(Guid studentId)
    {
        var lessons = await _lessonRepository.GetByStudentIdAsync(studentId);
        return _mapper.Map<List<LessonResponseDto>>(lessons);
    }

    public async Task<LessonResponseDto> CreateAsync(CreateLessonDto dto)
    {
        var result = await _createValidator.ValidateAsync(dto);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);

        var (student, subject) = await LoadStudentAndSubjectAsync(dto);
        await EnsureNoOverlapAsync(dto.StartTime, dto.DurationMinutes, excludeLessonId: null);

        var lesson = _mapper.Map<Lesson>(dto);
        lesson.Id = Guid.NewGuid();
        lesson.Status = LessonStatus.Scheduled;
        lesson.Price = LessonRules.CalculatePrice(subject.HourlyRate, dto.DurationMinutes, student.DiscountPercent);

        var created = await _lessonRepository.AddAsync(lesson);
        _logger.LogInformation("Lesson {LessonId} scheduled for student {StudentId} at {StartTime}",
            created.Id, created.StudentId, created.StartTime);

        var response = _mapper.Map<LessonResponseDto>(created);
        response.StudentName = student.FullName;
        response.SubjectName = subject.Name;
        return response;
    }

    public async Task<bool> UpdateAsync(UpdateLessonDto dto)
    {
        var result = await _updateValidator.ValidateAsync(dto);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);

        var existing = await _lessonRepository.GetByIdAsync(dto.Id);
        if (existing is null)
        {
            _logger.LogWarning("Lesson {LessonId} not found for update", dto.Id);
            return false;
        }

        var (student, subject) = await LoadStudentAndSubjectAsync(dto);

        if (dto.StartTime != existing.StartTime && dto.StartTime <= Now)
            throw ValidationErrors.For(nameof(UpdateLessonDto.StartTime), MovedToPastMessage);

        if (dto.Status != LessonStatus.Cancelled)
            await EnsureNoOverlapAsync(dto.StartTime, dto.DurationMinutes, dto.Id);

        _mapper.Map(dto, existing);
        existing.Price = LessonRules.CalculatePrice(subject.HourlyRate, dto.DurationMinutes, student.DiscountPercent);

        var updated = await _lessonRepository.UpdateAsync(existing);
        _logger.LogInformation("Lesson {LessonId} updated: {Updated}", dto.Id, updated);
        return updated;
    }

    public async Task<bool> ChangeStatusAsync(Guid id, LessonStatus status)
    {
        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown lesson status.");

        var existing = await _lessonRepository.GetByIdAsync(id);
        if (existing is null)
            return false;

        // A cancelled lesson frees its slot, so restoring it must not collide with a lesson booked meanwhile.
        if (existing.Status == LessonStatus.Cancelled && status != LessonStatus.Cancelled)
            await EnsureNoOverlapAsync(existing.StartTime, existing.DurationMinutes, existing.Id);

        existing.Status = status;
        var updated = await _lessonRepository.UpdateAsync(existing);
        _logger.LogInformation("Lesson {LessonId} status changed to {Status}", id, status);
        return updated;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var deleted = await _lessonRepository.DeleteAsync(id);
        _logger.LogInformation("Lesson {LessonId} delete requested: {Deleted}", id, deleted);
        return deleted;
    }

    private DateTime Now => _timeProvider.GetLocalNow().DateTime;

    private async Task<(Student Student, Subject Subject)> LoadStudentAndSubjectAsync(CreateLessonDto dto)
    {
        var student = await _studentRepository.GetByIdAsync(dto.StudentId)
            ?? throw ValidationErrors.For(nameof(CreateLessonDto.StudentId), StudentNotFoundMessage);
        var subject = await _subjectRepository.GetByIdAsync(dto.SubjectId)
            ?? throw ValidationErrors.For(nameof(CreateLessonDto.SubjectId), SubjectNotFoundMessage);
        return (student, subject);
    }

    private async Task EnsureNoOverlapAsync(DateTime start, int durationMinutes, Guid? excludeLessonId)
    {
        // Any lesson that could overlap must start no earlier than (start - longest lesson) and before our end.
        var windowStart = start.AddMinutes(-_options.CurrentValue.MaxLessonDurationMinutes);
        var windowEnd = start.AddMinutes(durationMinutes);
        var candidates = await _lessonRepository.GetStartingBetweenAsync(windowStart, windowEnd);

        var conflict = candidates.FirstOrDefault(l =>
            l.Id != excludeLessonId &&
            l.Status != LessonStatus.Cancelled &&
            LessonRules.Overlaps(start, durationMinutes, l.StartTime, l.DurationMinutes));

        if (conflict is not null)
        {
            throw ValidationErrors.For(nameof(CreateLessonDto.StartTime),
                $"{OverlapMessagePrefix} ({conflict.StartTime:dd.MM.yyyy HH:mm}–{conflict.EndTime:HH:mm}).");
        }
    }
}
