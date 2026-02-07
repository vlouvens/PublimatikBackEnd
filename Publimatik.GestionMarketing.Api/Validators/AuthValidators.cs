using FluentValidation;
using Publimatik.Marketing.Application.DTOs.Auth;

namespace Publimatik.GestionMarketing.Api.Validators;

/// <summary>
/// Validateur pour les données d'inscription
/// </summary>
public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("L'email est requis")
            .EmailAddress().WithMessage("Format d'email invalide")
            .MaximumLength(254).WithMessage("L'email ne peut pas dépasser 254 caractères");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Le mot de passe est requis")
            .MinimumLength(8).WithMessage("Le mot de passe doit contenir au moins 8 caractères")
            .MaximumLength(128).WithMessage("Le mot de passe ne peut pas dépasser 128 caractères")
            .Must(BeValidPassword).WithMessage("Le mot de passe doit contenir au moins une majuscule, une minuscule, un chiffre et un caractère spécial");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Le nom est requis")
            .MaximumLength(100).WithMessage("Le nom ne peut pas dépasser 100 caractères")
            .Matches(@"^[a-zA-ZÀ-ÿ\s'-]+$").WithMessage("Le nom ne peut contenir que des lettres, espaces, apostrophes et tirets");

        RuleFor(x => x.Company)
            .MaximumLength(200).WithMessage("Le nom de l'entreprise ne peut pas dépasser 200 caractères")
            .When(x => !string.IsNullOrEmpty(x.Company));

        RuleFor(x => x.Language)
            .Must(BeValidLanguage).WithMessage("La langue doit être 'fr', 'en', 'es' ou 'de'")
            .When(x => !string.IsNullOrEmpty(x.Language));
    }

    private static bool BeValidLanguage(string? language)
    {
        if (string.IsNullOrEmpty(language)) return true; // Optionnel
        var validLanguages = new[] { "fr", "en", "es", "de" };
        return validLanguages.Contains(language.ToLowerInvariant());
    }

    private static bool BeValidPassword(string password)
    {
        if (string.IsNullOrEmpty(password)) return false;

        bool hasUpper = password.Any(char.IsUpper);
        bool hasLower = password.Any(char.IsLower);
        bool hasDigit = password.Any(char.IsDigit);
        bool hasSpecial = password.Any(c => "!@#$%^&*()_+-=[]{}|;:,.<>?".Contains(c));

        return hasUpper && hasLower && hasDigit && hasSpecial;
    }
}

/// <summary>
/// Validateur pour les données de connexion
/// </summary>
public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("L'email est requis")
            .EmailAddress().WithMessage("Format d'email invalide");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Le mot de passe est requis");
    }
}

/// <summary>
/// Validateur pour le rafraîchissement de token
/// </summary>
public class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshTokenRequestValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithMessage("Le token de rafraîchissement est requis");

        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Le token JWT est requis");
    }
}

/// <summary>
/// Validateur pour la réinitialisation de mot de passe
/// </summary>
public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Le token de réinitialisation est requis");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("Le nouveau mot de passe est requis")
            .MinimumLength(8).WithMessage("Le mot de passe doit contenir au moins 8 caractères")
            .MaximumLength(128).WithMessage("Le mot de passe ne peut pas dépasser 128 caractères")
            .Must(BeValidPassword).WithMessage("Le mot de passe doit contenir au moins une majuscule, une minuscule, un chiffre et un caractère spécial");
    }

    private static bool BeValidPassword(string password)
    {
        if (string.IsNullOrEmpty(password)) return false;

        bool hasUpper = password.Any(char.IsUpper);
        bool hasLower = password.Any(char.IsLower);
        bool hasDigit = password.Any(char.IsDigit);
        bool hasSpecial = password.Any(c => "!@#$%^&*()_+-=[]{}|;:,.<>?".Contains(c));

        return hasUpper && hasLower && hasDigit && hasSpecial;
    }
}
