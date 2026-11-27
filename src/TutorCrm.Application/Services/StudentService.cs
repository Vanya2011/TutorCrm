using AutoMapper;
using FluentValidation;
using Microsoft.Extensions.Logging;
using TutorCrm.Application.Common;
using TutorCrm.Application.DTOs.Student;
using TutorCrm.Application.Interfaces;
using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Interfaces;

namespace TutorCrm.Application.Services;

public class StudentService : IStudentService
{
    public const string DuplicateEmailMessage = "Учень з таким email вже існує.";

    private readonly IStudentRepository _repository;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateStudentDto> _createValidator;
    private readonly IValidator<UpdateStudentDto> _updateValidator;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<StudentService> _logger;

    public StudentService(
        IStudentRepository repository,
        IMapper mapper,
        IValidator<CreateStudentDto> createValidator,
        IValidator<UpdateStudentDto> updateValidator,
        TimeProvider timeProvider,
        ILogger<StudentService> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<StudentResponseDto>> GetAllAsync()
    {
        var students = await _repository.GetAllAsync();
        return _mapper.Map<List<StudentResponseDto>>(students);
    }

    public async Task<StudentResponseDto?> GetByIdAsync(Guid id)
    {
        var student = await _repository.GetByIdAsync(id);
        return student is null ? null : _mapper.Map<StudentResponseDto>(student);
    }

    public async Task<StudentResponseDto> CreateAsync(CreateStudentDto dto)
    {
        var result = await _createValidator.ValidateAsync(dto);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);

        if (await _repository.EmailExistsAsync(dto.Email.Trim()))
            throw ValidationErrors.For(nameof(CreateStudentDto.Email), DuplicateEmailMessage);

        var student = _mapper.Map<Student>(dto);
        student.Id = Guid.NewGuid();
        student.CreatedAt = _timeProvider.GetLocalNow().DateTime;

        var created = await _repository.AddAsync(student);
        _logger.LogInformation("Student {StudentId} created", created.Id);
        return _mapper.Map<StudentResponseDto>(created);
    }

    public async Task<bool> UpdateAsync(UpdateStudentDto dto)
    {
        var result = await _updateValidator.ValidateAsync(dto);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);

        var existing = await _repository.GetByIdAsync(dto.Id);
        if (existing is null)
        {
            _logger.LogWarning("Student {StudentId} not found for update", dto.Id);
            return false;
        }

        if (await _repository.EmailExistsAsync(dto.Email.Trim(), dto.Id))
            throw ValidationErrors.For(nameof(UpdateStudentDto.Email), DuplicateEmailMessage);

        _mapper.Map(dto, existing);
        var updated = await _repository.UpdateAsync(existing);
        _logger.LogInformation("Student {StudentId} updated: {Updated}", dto.Id, updated);
        return updated;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var deleted = await _repository.DeleteAsync(id);
        _logger.LogInformation("Student {StudentId} delete requested: {Deleted}", id, deleted);
        return deleted;
    }
}
