# TutorCRM

CRM-система для репетиторів на ASP.NET Core MVC (.NET 10): облік учнів, предметів, занять і оплат,
розрахунок балансу, список боржників і звіт про дохід. Курсова робота з тестування ПЗ:
модульні тести (xUnit + Moq) та автоматизовані UI-тести (Selenium WebDriver).

## Структура

```
src/
  TutorCrm.Domain/          сутності (Student, Subject, Lesson, Payment) та інтерфейси репозиторіїв
  TutorCrm.Application/     DTO, сервіси, валідатори FluentValidation, бізнес-правила, MappingProfile, TutoringOptions
  TutorCrm.Infrastructure/  EF Core + PostgreSQL: ApplicationDbContext, конфігурації, репозиторії, міграції, seed-дані
  TutorCrm.Web/             MVC-контролери, Razor-представлення, DI
tests/
  TutorCrm.UnitTests/       xUnit + Moq: правила, валідатори, сервіси, контролери, маппінг
  TutorCrm.UiTests/         xUnit + Selenium (Page Object), black-box тести запущеного сайту
```

## Бізнес-правила

- Заняття не можуть перетинатися в часі (інтервали `[start, end)`: заняття «впритул» дозволені); скасоване заняття звільняє слот.
- Не можна запланувати заняття в минулому; тривалість — від `MinLessonDurationMinutes` до `MaxLessonDurationMinutes` (30–180 хв).
- Вартість заняття = ставка предмета × години × (1 − знижка учня).
- Баланс учня = оплати − проведені заняття − пропущені заняття (якщо `ChargeForMissedLessons`). Скасовані та заплановані — безкоштовні.
- Боржники — учні з балансом нижче `DebtThreshold`. Сума оплати має бути > 0.

Налаштування — секція `Tutoring` у `src/TutorCrm.Web/appsettings.json`.

## Запуск

Потрібні .NET 10 SDK, Docker і Google Chrome (для UI-тестів).

```powershell
docker compose up -d
dotnet run --project src/TutorCrm.Web --launch-profile http
```

Сайт: http://localhost:5150. PostgreSQL слухає порт 5433; міграції та демо-дані застосовуються автоматично під час старту.

## Тести

```powershell
dotnet test tests/TutorCrm.UnitTests
```

UI-тести працюють із уже запущеним сайтом (спочатку запустіть застосунок):

```powershell
dotnet test tests/TutorCrm.UiTests
```

Змінні середовища для UI-тестів:

| Змінна | За замовчуванням | Призначення |
|---|---|---|
| `TUTORCRM_BASE_URL` | `http://localhost:5150` | адреса сайту |
| `TUTORCRM_HEADLESS` | `true` | `false` — показувати вікно браузера |
| `TUTORCRM_SCREENSHOTS` | `bin/.../screenshots` | тека для скриншотів ключових кроків |

Chromedriver завантажується автоматично (Selenium Manager). Кожен тест прибирає створені ним дані.

## Міграції

```powershell
dotnet tool restore
dotnet ef migrations add <Name> -p src/TutorCrm.Infrastructure -s src/TutorCrm.Web -o Data/Migrations
```
