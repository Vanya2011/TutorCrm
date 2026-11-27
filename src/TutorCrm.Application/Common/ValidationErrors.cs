using FluentValidation;
using FluentValidation.Results;

namespace TutorCrm.Application.Common;

public static class ValidationErrors
{
    /// <summary>Creates a ValidationException bound to a single form field.</summary>
    public static ValidationException For(string propertyName, string message) =>
        new(new[] { new ValidationFailure(propertyName, message) });
}
