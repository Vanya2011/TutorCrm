using AutoMapper;
using TutorCrm.Application.DTOs.Lesson;
using TutorCrm.Application.DTOs.Payment;
using TutorCrm.Application.DTOs.Student;
using TutorCrm.Application.DTOs.Subject;
using TutorCrm.Domain.Entities;

namespace TutorCrm.Application.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Student
        CreateMap<Student, StudentResponseDto>();
        CreateMap<StudentResponseDto, UpdateStudentDto>();
        CreateMap<CreateStudentDto, Student>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.CreatedAt, o => o.Ignore())
            .ForMember(d => d.Lessons, o => o.Ignore())
            .ForMember(d => d.Payments, o => o.Ignore())
            .ForMember(d => d.FullName, o => o.MapFrom(s => s.FullName.Trim()))
            .ForMember(d => d.Email, o => o.MapFrom(s => s.Email.Trim()))
            .ForMember(d => d.Phone, o => o.MapFrom(s => s.Phone.Trim()))
            .ForMember(d => d.Grade, o => o.MapFrom(s => s.Grade ?? string.Empty))
            .ForMember(d => d.ParentContact, o => o.MapFrom(s => s.ParentContact ?? string.Empty))
            .ForMember(d => d.Notes, o => o.MapFrom(s => s.Notes ?? string.Empty));
        CreateMap<UpdateStudentDto, Student>()
            .IncludeBase<CreateStudentDto, Student>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.Id));

        // Subject
        CreateMap<Subject, SubjectResponseDto>();
        CreateMap<SubjectResponseDto, UpdateSubjectDto>();
        CreateMap<CreateSubjectDto, Subject>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.Lessons, o => o.Ignore())
            .ForMember(d => d.Name, o => o.MapFrom(s => s.Name.Trim()))
            .ForMember(d => d.Description, o => o.MapFrom(s => s.Description ?? string.Empty));
        CreateMap<UpdateSubjectDto, Subject>()
            .IncludeBase<CreateSubjectDto, Subject>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.Id));

        // Lesson
        CreateMap<Lesson, LessonResponseDto>()
            .ForMember(d => d.StudentName, o => o.MapFrom(s => s.Student != null ? s.Student.FullName : string.Empty))
            .ForMember(d => d.SubjectName, o => o.MapFrom(s => s.Subject != null ? s.Subject.Name : string.Empty));
        CreateMap<LessonResponseDto, UpdateLessonDto>();
        CreateMap<CreateLessonDto, Lesson>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.Student, o => o.Ignore())
            .ForMember(d => d.Subject, o => o.Ignore())
            .ForMember(d => d.Status, o => o.Ignore())
            .ForMember(d => d.Price, o => o.Ignore())
            .ForMember(d => d.Notes, o => o.MapFrom(s => s.Notes ?? string.Empty));
        CreateMap<UpdateLessonDto, Lesson>()
            .IncludeBase<CreateLessonDto, Lesson>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.Id))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.Status));

        // Payment
        CreateMap<Payment, PaymentResponseDto>()
            .ForMember(d => d.StudentName, o => o.MapFrom(s => s.Student != null ? s.Student.FullName : string.Empty));
        CreateMap<PaymentResponseDto, UpdatePaymentDto>();
        CreateMap<CreatePaymentDto, Payment>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.Student, o => o.Ignore())
            .ForMember(d => d.Comment, o => o.MapFrom(s => s.Comment ?? string.Empty));
        CreateMap<UpdatePaymentDto, Payment>()
            .IncludeBase<CreatePaymentDto, Payment>()
            .ForMember(d => d.Id, o => o.MapFrom(s => s.Id));
    }
}
