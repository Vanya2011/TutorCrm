using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Enums;

namespace TutorCrm.Infrastructure.Data.Configurations;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.FullName).IsRequired().HasMaxLength(100);
        builder.Property(s => s.Email).IsRequired().HasMaxLength(150);
        builder.Property(s => s.Phone).IsRequired().HasMaxLength(20);
        builder.Property(s => s.Grade).HasMaxLength(50);
        builder.Property(s => s.ParentContact).HasMaxLength(150);
        builder.Property(s => s.Notes).HasMaxLength(1000);
        builder.Property(s => s.DiscountPercent).HasPrecision(5, 2);
        builder.HasIndex(s => s.Email).IsUnique();

        builder.HasMany(s => s.Lessons).WithOne(l => l.Student).HasForeignKey(l => l.StudentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(s => s.Payments).WithOne(p => p.Student).HasForeignKey(p => p.StudentId).OnDelete(DeleteBehavior.Cascade);

        builder.HasData(
            new Student
            {
                Id = SeedData.OlenaId, FullName = "Олена Коваленко", Email = "olena.kovalenko@example.com",
                Phone = "+380501112233", Grade = "9 клас", ParentContact = "Ірина Коваленко, +380501112200",
                Notes = "Підготовка до ДПА", DiscountPercent = 0, CreatedAt = new DateTime(2026, 9, 1, 10, 0, 0)
            },
            new Student
            {
                Id = SeedData.MaksymId, FullName = "Максим Шевченко", Email = "maksym.shevchenko@example.com",
                Phone = "+380672223344", Grade = "11 клас", ParentContact = "Андрій Шевченко, +380672223300",
                Notes = "Підготовка до НМТ", DiscountPercent = 10, CreatedAt = new DateTime(2026, 9, 2, 12, 0, 0)
            });
    }
}

public class SubjectConfiguration : IEntityTypeConfiguration<Subject>
{
    public void Configure(EntityTypeBuilder<Subject> builder)
    {
        builder.ToTable("Subjects");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Name).IsRequired().HasMaxLength(100);
        builder.Property(s => s.Description).HasMaxLength(500);
        builder.Property(s => s.HourlyRate).HasPrecision(10, 2);
        builder.HasIndex(s => s.Name).IsUnique();

        builder.HasMany(s => s.Lessons).WithOne(l => l.Subject).HasForeignKey(l => l.SubjectId).OnDelete(DeleteBehavior.Restrict);

        builder.HasData(
            new Subject { Id = SeedData.MathId, Name = "Математика", Description = "Алгебра та геометрія", HourlyRate = 400 },
            new Subject { Id = SeedData.EnglishId, Name = "Англійська мова", Description = "Граматика, розмовна практика", HourlyRate = 350 },
            new Subject { Id = SeedData.PhysicsId, Name = "Фізика", Description = "Механіка, електрика, оптика", HourlyRate = 450 });
    }
}

public class LessonConfiguration : IEntityTypeConfiguration<Lesson>
{
    public void Configure(EntityTypeBuilder<Lesson> builder)
    {
        builder.ToTable("Lessons");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Notes).HasMaxLength(1000);
        builder.Property(l => l.Price).HasPrecision(10, 2);
        builder.Ignore(l => l.EndTime);
        builder.HasIndex(l => l.StartTime);

        builder.HasData(
            new Lesson
            {
                Id = Guid.Parse("d1e2f3a4-0000-4000-8000-000000000001"), StudentId = SeedData.OlenaId, SubjectId = SeedData.MathId,
                StartTime = new DateTime(2026, 10, 5, 15, 0, 0), DurationMinutes = 60, Status = LessonStatus.Completed,
                Notes = "Квадратні рівняння", Price = 400
            },
            new Lesson
            {
                Id = Guid.Parse("d1e2f3a4-0000-4000-8000-000000000002"), StudentId = SeedData.OlenaId, SubjectId = SeedData.MathId,
                StartTime = new DateTime(2026, 10, 12, 15, 0, 0), DurationMinutes = 90, Status = LessonStatus.Completed,
                Notes = "Теорема Віета", Price = 600
            },
            new Lesson
            {
                Id = Guid.Parse("d1e2f3a4-0000-4000-8000-000000000003"), StudentId = SeedData.MaksymId, SubjectId = SeedData.PhysicsId,
                StartTime = new DateTime(2026, 10, 6, 17, 0, 0), DurationMinutes = 60, Status = LessonStatus.Completed,
                Notes = "Закони Ньютона", Price = 405
            },
            new Lesson
            {
                Id = Guid.Parse("d1e2f3a4-0000-4000-8000-000000000004"), StudentId = SeedData.MaksymId, SubjectId = SeedData.EnglishId,
                StartTime = new DateTime(2026, 10, 13, 17, 0, 0), DurationMinutes = 60, Status = LessonStatus.Missed,
                Notes = string.Empty, Price = 315
            });
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Amount).HasPrecision(10, 2);
        builder.Property(p => p.Method).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Comment).HasMaxLength(500);
        builder.HasIndex(p => p.PaymentDate);

        builder.HasData(
            new Payment
            {
                Id = Guid.Parse("e1f2a3b4-0000-4000-8000-000000000001"), StudentId = SeedData.OlenaId, Amount = 1000,
                PaymentDate = new DateTime(2026, 10, 1), Method = PaymentMethod.Card, Comment = "Оплата за жовтень"
            },
            new Payment
            {
                Id = Guid.Parse("e1f2a3b4-0000-4000-8000-000000000002"), StudentId = SeedData.MaksymId, Amount = 300,
                PaymentDate = new DateTime(2026, 10, 6), Method = PaymentMethod.Cash, Comment = string.Empty
            });
    }
}
