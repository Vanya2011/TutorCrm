using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TutorCrm.Application.Interfaces;
using TutorCrm.Application.Mapping;
using TutorCrm.Application.Options;
using TutorCrm.Application.Services;
using TutorCrm.Domain.Interfaces;
using TutorCrm.Infrastructure.Data;
using TutorCrm.Infrastructure.Repositories;

namespace TutorCrm.Web.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString));

        services.AddScoped<IStudentRepository, StudentRepository>();
        services.AddScoped<ISubjectRepository, SubjectRepository>();
        services.AddScoped<ILessonRepository, LessonRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        return services;
    }

    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<TutoringOptions>(configuration.GetSection(TutoringOptions.SectionName));
        services.AddSingleton(TimeProvider.System);

        services.AddAutoMapper(cfg =>
        {
            cfg.LicenseKey = configuration["AutoMapper:LicenseKey"];
            cfg.AddProfile<MappingProfile>();
        });
        services.AddValidatorsFromAssemblyContaining<MappingProfile>();

        services.AddScoped<IStudentService, StudentService>();
        services.AddScoped<ISubjectService, SubjectService>();
        services.AddScoped<ILessonService, LessonService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IReportService, ReportService>();
        return services;
    }
}
