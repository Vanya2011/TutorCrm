using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using TutorCrm.Infrastructure.Data;
using TutorCrm.Web.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    // Validation is done by FluentValidation in the services; don't add implicit [Required] for non-nullable strings.
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "Поле обов'язкове.");
    messages.SetMissingBindRequiredValueAccessor(_ => "Поле обов'язкове.");
    messages.SetMissingKeyOrValueAccessor(() => "Поле обов'язкове.");
    messages.SetAttemptedValueIsInvalidAccessor((value, _) => $"Значення '{value}' некоректне.");
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Значення '{value}' некоректне.");
    messages.SetUnknownValueIsInvalidAccessor(_ => "Некоректне значення.");
    messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Некоректне значення.");
    messages.SetValueIsInvalidAccessor(value => $"Значення '{value}' некоректне.");
    messages.SetValueMustBeANumberAccessor(_ => "Значення має бути числом.");
    messages.SetNonPropertyValueMustBeANumberAccessor(() => "Значення має бути числом.");
});

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication(builder.Configuration);

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/StatusCode/{0}");

// HTML number and datetime-local inputs always post invariant values ("12.50", "2026-12-01T10:00").
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture),
    SupportedCultures = [CultureInfo.InvariantCulture],
    SupportedUICultures = [CultureInfo.InvariantCulture],
    RequestCultureProviders = []
});

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

public partial class Program;
