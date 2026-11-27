using System.Globalization;
using Microsoft.AspNetCore.Mvc.Rendering;
using TutorCrm.Domain.Enums;

namespace TutorCrm.Web.Helpers;

/// <summary>Formatting and Ukrainian labels used by the Razor views.</summary>
public static class Display
{
    private static readonly CultureInfo Uk = CultureInfo.GetCultureInfo("uk-UA");

    public static string Money(decimal value) => value.ToString("N2", Uk) + " грн";

    /// <summary>Machine-readable value for data-value attributes (used by UI tests).</summary>
    public static string Raw(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);

    public static string DateTime(DateTime value) => value.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);

    public static string Date(DateTime value) => value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    public static string Status(LessonStatus status) => status switch
    {
        LessonStatus.Scheduled => "Заплановано",
        LessonStatus.Completed => "Проведено",
        LessonStatus.Cancelled => "Скасовано",
        LessonStatus.Missed => "Пропущено",
        _ => status.ToString()
    };

    public static string StatusBadge(LessonStatus status) => status switch
    {
        LessonStatus.Scheduled => "bg-primary",
        LessonStatus.Completed => "bg-success",
        LessonStatus.Cancelled => "bg-secondary",
        LessonStatus.Missed => "bg-danger",
        _ => "bg-light"
    };

    public static string Method(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "Готівка",
        PaymentMethod.Card => "Картка",
        PaymentMethod.Transfer => "Переказ",
        _ => method.ToString()
    };

    public static IEnumerable<SelectListItem> StatusOptions(LessonStatus selected) =>
        Enum.GetValues<LessonStatus>().Select(s => new SelectListItem(Status(s), s.ToString(), s == selected));

    public static IEnumerable<SelectListItem> MethodOptions(PaymentMethod selected) =>
        Enum.GetValues<PaymentMethod>().Select(m => new SelectListItem(Method(m), m.ToString(), m == selected));
}
