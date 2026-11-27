using AutoMapper;
using FluentValidation;
using Microsoft.Extensions.Logging;
using TutorCrm.Application.Common;
using TutorCrm.Application.DTOs.Payment;
using TutorCrm.Application.Interfaces;
using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Interfaces;

namespace TutorCrm.Application.Services;

public class PaymentService : IPaymentService
{
    public const string StudentNotFoundMessage = "Учня не знайдено.";

    private readonly IPaymentRepository _paymentRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly IMapper _mapper;
    private readonly IValidator<CreatePaymentDto> _createValidator;
    private readonly IValidator<UpdatePaymentDto> _updateValidator;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(
        IPaymentRepository paymentRepository,
        IStudentRepository studentRepository,
        IMapper mapper,
        IValidator<CreatePaymentDto> createValidator,
        IValidator<UpdatePaymentDto> updateValidator,
        ILogger<PaymentService> logger)
    {
        _paymentRepository = paymentRepository;
        _studentRepository = studentRepository;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _logger = logger;
    }

    public async Task<IReadOnlyList<PaymentResponseDto>> GetAllAsync()
    {
        var payments = await _paymentRepository.GetAllAsync();
        return _mapper.Map<List<PaymentResponseDto>>(payments);
    }

    public async Task<PaymentResponseDto?> GetByIdAsync(Guid id)
    {
        var payment = await _paymentRepository.GetByIdAsync(id);
        return payment is null ? null : _mapper.Map<PaymentResponseDto>(payment);
    }

    public async Task<IReadOnlyList<PaymentResponseDto>> GetByStudentIdAsync(Guid studentId)
    {
        var payments = await _paymentRepository.GetByStudentIdAsync(studentId);
        return _mapper.Map<List<PaymentResponseDto>>(payments);
    }

    public async Task<PaymentResponseDto> CreateAsync(CreatePaymentDto dto)
    {
        var result = await _createValidator.ValidateAsync(dto);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);

        var student = await _studentRepository.GetByIdAsync(dto.StudentId)
            ?? throw ValidationErrors.For(nameof(CreatePaymentDto.StudentId), StudentNotFoundMessage);

        var payment = _mapper.Map<Payment>(dto);
        payment.Id = Guid.NewGuid();

        var created = await _paymentRepository.AddAsync(payment);
        _logger.LogInformation("Payment {PaymentId} of {Amount} added for student {StudentId}",
            created.Id, created.Amount, created.StudentId);

        var response = _mapper.Map<PaymentResponseDto>(created);
        response.StudentName = student.FullName;
        return response;
    }

    public async Task<bool> UpdateAsync(UpdatePaymentDto dto)
    {
        var result = await _updateValidator.ValidateAsync(dto);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);

        var existing = await _paymentRepository.GetByIdAsync(dto.Id);
        if (existing is null)
        {
            _logger.LogWarning("Payment {PaymentId} not found for update", dto.Id);
            return false;
        }

        if (await _studentRepository.GetByIdAsync(dto.StudentId) is null)
            throw ValidationErrors.For(nameof(UpdatePaymentDto.StudentId), StudentNotFoundMessage);

        _mapper.Map(dto, existing);
        return await _paymentRepository.UpdateAsync(existing);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var deleted = await _paymentRepository.DeleteAsync(id);
        _logger.LogInformation("Payment {PaymentId} delete requested: {Deleted}", id, deleted);
        return deleted;
    }
}
