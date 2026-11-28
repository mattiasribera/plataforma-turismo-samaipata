using System.ComponentModel.DataAnnotations;

namespace Samaipata.API.Shared;

public class NotDefaultGuidAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is Guid guid)
        {
            if (guid == Guid.Empty)
            {
                return new ValidationResult("El valor no puede ser Guid.Empty.");
            }
        }
        else if (value != null)
        {
            return new ValidationResult("El valor debe ser del tipo Guid.");
        }

        return ValidationResult.Success;
    }
}