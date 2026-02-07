using System.Text.RegularExpressions;
using Publimatik.Marketing.Application.DTOs.Users;
using Publimatik.Marketing.Application.Interfaces.Validation;

namespace Publimatik.Marketing.Application.Services.Validation;

/// <summary>
/// Service de validation des données utilisateur
/// </summary>
public class UserValidationService : IUserValidationService
{
    private static readonly Regex EmailRegex = new(
        @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex NameRegex = new(
        @"^[a-zA-Z\u00C0-\u017F\s\-'\.]{2,100}$",
        RegexOptions.Compiled);

    private static readonly HashSet<string> ValidRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "User", "Admin", "SuperAdmin"
    };

    public ValidationResult ValidateCreateUserRequest(CreateUserRequest request)
    {
        var errors = new List<string>();

        // Validation du nom
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            errors.Add("Le nom est obligatoire");
        }
        else if (!IsValidName(request.Name))
        {
            errors.Add("Le nom contient des caractères non valides ou est trop long");
        }

        // Validation de l'email
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            errors.Add("L'email est obligatoire");
        }
        else if (!IsValidEmail(request.Email))
        {
            errors.Add("L'format de l'email n'est pas valide");
        }

        // Validation du mot de passe
        if (string.IsNullOrWhiteSpace(request.Password))
        {
            errors.Add("Le mot de passe est obligatoire");
        }

        // Validation du rôle
        if (!IsValidRole(request.Role))
        {
            errors.Add($"Le rôle '{request.Role}' n'est pas valide");
        }

        // Validation de la société (optionnelle)
        if (!string.IsNullOrWhiteSpace(request.Company) && request.Company.Length > 200)
        {
            errors.Add("Le nom de la société ne peut pas dépasser 200 caractères");
        }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }

    public ValidationResult ValidateUpdateUserRequest(UpdateUserRequest request)
    {
        var errors = new List<string>();

        // Validation du nom (si fourni)
        if (request.Name != null)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                errors.Add("Le nom ne peut pas être vide s'il est fourni");
            }
            else if (!IsValidName(request.Name))
            {
                errors.Add("Le nom contient des caractères non valides ou est trop long");
            }
        }

        // Validation de la société (si fournie)
        if (request.Company != null && request.Company.Length > 200)
        {
            errors.Add("Le nom de la société ne peut pas dépasser 200 caractères");
        }

        // // Validation de l'URL de l'image de profil (si fournie)
        // if (!string.IsNullOrWhiteSpace(request.ProfileImageUrl) && 
        //     !Uri.TryCreate(request.ProfileImageUrl, UriKind.Absolute, out _))
        // {
        //     errors.Add("L'URL de l'image de profil n'est pas valide");
        // }

        return errors.Count == 0 ? ValidationResult.Success() : ValidationResult.Failure(errors);
    }

    public bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        if (email.Length > 254) // RFC 5321 limite
            return false;

        return EmailRegex.IsMatch(email);
    }

    public bool IsValidName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        if (name.Length > 100)
            return false;

        return NameRegex.IsMatch(name);
    }

    public bool IsValidRole(string role)
    {
        if (string.IsNullOrWhiteSpace(role))
            return false;

        return ValidRoles.Contains(role);
    }
}
