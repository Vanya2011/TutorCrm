using TutorCrm.Application.DTOs.Lesson;
using TutorCrm.Application.DTOs.Payment;
using TutorCrm.Application.DTOs.Reports;
using TutorCrm.Application.DTOs.Student;
using TutorCrm.Application.DTOs.Subject;
using TutorCrm.Domain.Enums;

namespace TutorCrm.Application.Interfaces;

public interface IStudentService
{
    Task<IReadOnlyList<StudentResponseDto>> GetAllAsync();
    Task<StudentResponseDto?> GetByIdAsync(Guid id);
    Task<StudentResponseDto> CreateAsync(CreateStudentDto dto);
    Task<bool> UpdateAsync(UpdateStudentDto dto);
    Task<bool> DeleteAsync(Guid id);
}

public interface ISubjectService
{
    Task<IReadOnlyList<SubjectResponseDto>> GetAllAsync();
    Task<SubjectResponseDto?> GetByIdAsync(Guid id);
    Task<SubjectResponseDto> CreateAsync(CreateSubjectDto dto);
    Task<bool> UpdateAsync(UpdateSubjectDto dto);

    /// <summary>Throws ValidationException when the subject still has lessons.</summary>
    Task<bool> DeleteAsync(Guid id);
}

public interface ILessonService
{
    Task<IReadOnlyList<LessonResponseDto>> GetAllAsync();
    Task<LessonResponseDto?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<LessonResponseDto>> GetByStudentIdAsync(Guid studentId);
    Task<LessonResponseDto> CreateAsync(CreateLessonDto dto);
    Task<bool> UpdateAsync(UpdateLessonDto dto);
    Task<bool> ChangeStatusAsync(Guid id, LessonStatus status);
    Task<bool> DeleteAsync(Guid id);
}

public interface IPaymentService
{
    Task<IReadOnlyList<PaymentResponseDto>> GetAllAsync();
    Task<PaymentResponseDto?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<PaymentResponseDto>> GetByStudentIdAsync(Guid studentId);
    Task<PaymentResponseDto> CreateAsync(CreatePaymentDto dto);
    Task<bool> UpdateAsync(UpdatePaymentDto dto);
    Task<bool> DeleteAsync(Guid id);
}

public interface IReportService
{
    Task<StudentBalanceDto?> GetStudentBalanceAsync(Guid studentId);
    Task<IReadOnlyList<StudentBalanceDto>> GetBalancesAsync();
    Task<IReadOnlyList<StudentBalanceDto>> GetDebtorsAsync();

    /// <summary>Income for the inclusive date range [from, to].</summary>
    Task<IncomeReportDto> GetIncomeReportAsync(DateTime from, DateTime to);
}
