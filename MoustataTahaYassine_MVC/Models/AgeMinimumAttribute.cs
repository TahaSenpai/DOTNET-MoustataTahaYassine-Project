using System.ComponentModel.DataAnnotations;

namespace MoustataTahaYassine_MVC.Models;

// Validation personnalisée : la date de naissance doit correspondre à un âge minimum
// (et ne pas être dans le futur ni absurde).
// Exemple : [AgeMinimum(16)]
public class AgeMinimumAttribute : ValidationAttribute
{
    private readonly int _ageMinimum;

    public AgeMinimumAttribute(int ageMinimum)
    {
        _ageMinimum = ageMinimum;
        ErrorMessage = $"Vous devez avoir au moins {ageMinimum} ans.";
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not DateTime date)
        {
            return ValidationResult.Success; // le champ vide est géré par [Required]
        }

        var aujourdhui = DateTime.Today;
        if (date > aujourdhui || date < aujourdhui.AddYears(-100))
        {
            return new ValidationResult("La date de naissance n'est pas valide.");
        }

        var age = aujourdhui.Year - date.Year;
        if (date.Date > aujourdhui.AddYears(-age)) age--;

        return age >= _ageMinimum ? ValidationResult.Success : new ValidationResult(ErrorMessage);
    }
}
