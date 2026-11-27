using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using TutorCrm.Application.Mapping;
using TutorCrm.Application.Options;
using TutorCrm.Domain.Entities;
using TutorCrm.Domain.Enums;

namespace TutorCrm.UnitTests.Helpers;

/// <summary>TimeProvider frozen at a given moment; local time zone is UTC so GetLocalNow() == the given time.</summary>
public sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;

    public FixedTimeProvider(DateTime now) => _now = new DateTimeOffset(now, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

public static class TestHelpers
{
    /// <summary>"Now" used by all time-dependent tests: 1 Dec 2026, 12:00.</summary>
    public static readonly DateTime Now = new(2026, 12, 1, 12, 0, 0);

    public static FixedTimeProvider Clock() => new(Now);

    public static IMapper CreateMapper() =>
        new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>(), NullLoggerFactory.Instance).CreateMapper();

    public static TutoringOptions DefaultOptions() => new()
    {
        MinLessonDurationMinutes = 30,
        MaxLessonDurationMinutes = 180,
        ChargeForMissedLessons = true,
        DebtThreshold = 0
    };

    public static IOptionsMonitor<TutoringOptions> Monitor(TutoringOptions options)
    {
        var monitor = new Mock<IOptionsMonitor<TutoringOptions>>();
        monitor.Setup(m => m.CurrentValue).Returns(options);
        return monitor.Object;
    }

    public static Student Student(decimal discount = 0, string name = "Іван Петренко") => new()
    {
        Id = Guid.NewGuid(),
        FullName = name,
        Email = $"{Guid.NewGuid():N}@example.com",
        Phone = "+380501234567",
        DiscountPercent = discount
    };

    public static Subject Subject(decimal rate = 400, string name = "Математика") => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        HourlyRate = rate
    };

    public static Lesson Lesson(DateTime start, int duration = 60, LessonStatus status = LessonStatus.Scheduled, decimal price = 400) => new()
    {
        Id = Guid.NewGuid(),
        StudentId = Guid.NewGuid(),
        SubjectId = Guid.NewGuid(),
        StartTime = start,
        DurationMinutes = duration,
        Status = status,
        Price = price
    };

    public static Payment Payment(decimal amount, DateTime? date = null, PaymentMethod method = PaymentMethod.Cash) => new()
    {
        Id = Guid.NewGuid(),
        StudentId = Guid.NewGuid(),
        Amount = amount,
        PaymentDate = date ?? Now.Date,
        Method = method
    };
}
