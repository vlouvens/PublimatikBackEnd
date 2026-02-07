using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Publimatik.Marketing.Application.Interfaces.Security;

namespace Publimatik.Marketing.Application.Services.Security;

/// <summary>
/// Service de hachage sécurisé des mots de passe utilisant BCrypt
/// </summary>
public class PasswordHashingService : IPasswordHashingService
{
    private const int WorkFactor = 12; // Coût computationnel pour BCrypt
    
    // Critères de mot de passe fort
    private static readonly Regex HasUpperCase = new(@"[A-Z]", RegexOptions.Compiled);
    private static readonly Regex HasLowerCase = new(@"[a-z]", RegexOptions.Compiled);
    private static readonly Regex HasDigits = new(@"\d", RegexOptions.Compiled);
    private static readonly Regex HasSpecialChar = new(@"[\W_]", RegexOptions.Compiled);
    private static readonly Regex HasMinimumLength = new(@".{8,}", RegexOptions.Compiled);

    public string HashPassword(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password, nameof(password));
        
        return BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);
    }

    public bool VerifyPassword(string password, string hashedPassword)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(hashedPassword))
            return false;

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hashedPassword);
        }
        catch (Exception)
        {
            // Log l'erreur si nécessaire, mais ne pas exposer les détails
            return false;
        }
    }

    public PasswordValidationResult ValidatePasswordStrength(string password)
    {
        var errors = new List<string>();
        var score = 0;

        if (string.IsNullOrWhiteSpace(password))
        {
            errors.Add("Le mot de passe est obligatoire");
            return new PasswordValidationResult(false, errors, 0);
        }

        // Vérifications de base
        if (!HasMinimumLength.IsMatch(password))
        {
            errors.Add("Le mot de passe doit contenir au moins 8 caractères");
        }
        else
        {
            score += 20;
        }

        if (!HasUpperCase.IsMatch(password))
        {
            errors.Add("Le mot de passe doit contenir au moins une lettre majuscule");
        }
        else
        {
            score += 20;
        }

        if (!HasLowerCase.IsMatch(password))
        {
            errors.Add("Le mot de passe doit contenir au moins une lettre minuscule");
        }
        else
        {
            score += 20;
        }

        if (!HasDigits.IsMatch(password))
        {
            errors.Add("Le mot de passe doit contenir au moins un chiffre");
        }
        else
        {
            score += 20;
        }

        if (!HasSpecialChar.IsMatch(password))
        {
            errors.Add("Le mot de passe doit contenir au moins un caractère spécial");
        }
        else
        {
            score += 20;
        }

        // Vérifications avancées
        if (password.Length >= 12)
            score += 10;

        if (password.Length >= 16)
            score += 10;

        // Vérifier les motifs courants faibles
        if (ContainsCommonPatterns(password))
        {
            errors.Add("Le mot de passe contient des motifs trop courants");
            score -= 30;
        }

        return new PasswordValidationResult(errors.Count == 0, errors, Math.Max(0, score));
    }

    private static bool ContainsCommonPatterns(string password)
    {
        var commonPatterns = new[]
        {
            "123456", "password", "admin", "qwerty", "abc123",
            "111111", "000000", "123123", "password123"
        };

        return commonPatterns.Any(pattern => 
            password.Contains(pattern, StringComparison.OrdinalIgnoreCase));
    }
}
