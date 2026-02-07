namespace Publimatik.Marketing.Application.Interfaces.Validation;

/// <summary>
/// Interface pour la validation des données utilisateur
/// </summary>
public interface IUserValidationService
{
    /// <summary>
    /// Valide les données de création d'un utilisateur
    /// </summary>
    /// <param name="request">Données de création</param>
    /// <returns>Résultat de validation</returns>
    ValidationResult ValidateCreateUserRequest(DTOs.Users.CreateUserRequest request);

    /// <summary>
    /// Valide les données de mise à jour d'un utilisateur
    /// </summary>
    /// <param name="request">Données de mise à jour</param>
    /// <returns>Résultat de validation</returns>
    ValidationResult ValidateUpdateUserRequest(DTOs.Users.UpdateUserRequest request);

    /// <summary>
    /// Valide un email
    /// </summary>
    /// <param name="email">Email à valider</param>
    /// <returns>True si l'email est valide</returns>
    bool IsValidEmail(string email);

    /// <summary>
    /// Valide un nom d'utilisateur
    /// </summary>
    /// <param name="name">Nom à valider</param>
    /// <returns>True si le nom est valide</returns>
    bool IsValidName(string? name);

    /// <summary>
    /// Valide un rôle
    /// </summary>
    /// <param name="role">Rôle à valider</param>
    /// <returns>True si le rôle est valide</returns>
    bool IsValidRole(string role);
}

/// <summary>
/// Résultat de validation
/// </summary>
public record ValidationResult(
    bool IsValid,
    List<string> Errors
)
{
    public static ValidationResult Success() => new(true, new List<string>());
    public static ValidationResult Failure(params string[] errors) => new(false, errors.ToList());
    public static ValidationResult Failure(List<string> errors) => new(false, errors);
}
