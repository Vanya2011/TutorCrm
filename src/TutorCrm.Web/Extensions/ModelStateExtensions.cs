using FluentValidation;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace TutorCrm.Web.Extensions;

public static class ModelStateExtensions
{
    /// <summary>Copies FluentValidation errors into ModelState so they render next to the form fields.</summary>
    public static void AddValidationErrors(this ModelStateDictionary modelState, ValidationException exception)
    {
        foreach (var error in exception.Errors)
        {
            modelState.AddModelError(error.PropertyName ?? string.Empty, error.ErrorMessage);
        }
    }
}
