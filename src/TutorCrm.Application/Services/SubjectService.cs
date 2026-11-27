using AutoMapper;
using FluentValidation;
using Microsoft.Extensions.Logging;
using TutorCrm.Application.Common;
using TutorCrm.Application.DTOs.Subject;
using TutorCrm.Application.Interfaces;
using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Interfaces;

namespace TutorCrm.Application.Services;

public class SubjectService : ISubjectService
{
    public const string DuplicateNameMessage = "Предмет з такою назвою вже існує.";
    public const string HasLessonsMessage = "Неможливо видалити предмет, за яким є заняття.";

    private readonly ISubjectRepository _repository;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateSubjectDto> _createValidator;
    private readonly IValidator<UpdateSubjectDto> _updateValidator;
    private readonly ILogger<SubjectService> _logger;

    public SubjectService(
        ISubjectRepository repository,
        IMapper mapper,
        IValidator<CreateSubjectDto> createValidator,
        IValidator<UpdateSubjectDto> updateValidator,
        ILogger<SubjectService> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _logger = logger;
    }

    public async Task<IReadOnlyList<SubjectResponseDto>> GetAllAsync()
    {
        var subjects = await _repository.GetAllAsync();
        return _mapper.Map<List<SubjectResponseDto>>(subjects);
    }

    public async Task<SubjectResponseDto?> GetByIdAsync(Guid id)
    {
        var subject = await _repository.GetByIdAsync(id);
        return subject is null ? null : _mapper.Map<SubjectResponseDto>(subject);
    }

    public async Task<SubjectResponseDto> CreateAsync(CreateSubjectDto dto)
    {
        var result = await _createValidator.ValidateAsync(dto);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);

        if (await _repository.NameExistsAsync(dto.Name.Trim()))
            throw ValidationErrors.For(nameof(CreateSubjectDto.Name), DuplicateNameMessage);

        var subject = _mapper.Map<Subject>(dto);
        subject.Id = Guid.NewGuid();

        var created = await _repository.AddAsync(subject);
        _logger.LogInformation("Subject {SubjectId} created", created.Id);
        return _mapper.Map<SubjectResponseDto>(created);
    }

    public async Task<bool> UpdateAsync(UpdateSubjectDto dto)
    {
        var result = await _updateValidator.ValidateAsync(dto);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);

        var existing = await _repository.GetByIdAsync(dto.Id);
        if (existing is null)
        {
            _logger.LogWarning("Subject {SubjectId} not found for update", dto.Id);
            return false;
        }

        if (await _repository.NameExistsAsync(dto.Name.Trim(), dto.Id))
            throw ValidationErrors.For(nameof(UpdateSubjectDto.Name), DuplicateNameMessage);

        _mapper.Map(dto, existing);
        return await _repository.UpdateAsync(existing);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        if (await _repository.HasLessonsAsync(id))
            throw ValidationErrors.For(string.Empty, HasLessonsMessage);

        var deleted = await _repository.DeleteAsync(id);
        _logger.LogInformation("Subject {SubjectId} delete requested: {Deleted}", id, deleted);
        return deleted;
    }
}
