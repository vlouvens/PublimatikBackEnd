using System.Security.Cryptography;

namespace Publimatik.Marketing.Application.Interfaces.Security;

/// <summary>
/// Interface pour le hachage sécurisé des mots de passe
/// </summary>
public interface IPasswordHashingService
{
    /// <summary>
    /// Hache un mot de passe avec un sel aléatoire
    /// </summary>
    /// <param name="password">Mot de passe en clair</param>
    /// <returns>Hash sécurisé du mot de passe</returns>
    string HashPassword(string password);

    /// <summary>
    /// Vérifie si un mot de passe correspond au hash
    /// </summary>
    /// <param name="password">Mot de passe en clair</param>
    /// <param name="hashedPassword">Hash à vérifier</param>
    /// <returns>True si le mot de passe est correct</returns>
    bool VerifyPassword(string password, string hashedPassword);

    /// <summary>
    /// Vérifie la robustesse d'un mot de passe
    /// </summary>
    /// <param name="password">Mot de passe à vérifier</param>
    /// <returns>Résultat de la validation</returns>
    PasswordValidationResult ValidatePasswordStrength(string password);
}

/// <summary>
/// Résultat de validation d'un mot de passe
/// </summary>
public record PasswordValidationResult(
    bool IsValid,
    List<string> Errors,
    int StrengthScore = 0
);
