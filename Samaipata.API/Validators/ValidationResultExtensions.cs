using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;

namespace Samaipata.API.Validators;

/// <summary>
/// Maps FluentValidation results to the ASP.NET Core validation problem shape.
/// The API has no FluentValidation auto-validation for controllers, so controllers
/// that accept validated DTOs call their validator explicitly and use this helper.
/// </summary>
public static class ValidationResultExtensions
{
    /// <summary>Builds a 400 response body grouping error messages by property name.</summary>
    /// <param name="result">A failed validation result.</param>
    /// <returns>A <see cref="ValidationProblemDetails"/> with one entry per invalid property.</returns>
    public static ValidationProblemDetails ToValidationProblem(this ValidationResult result)
    {
        var errors = result.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

        return new ValidationProblemDetails(errors) { Status = StatusCodes.Status400BadRequest };
    }
}
