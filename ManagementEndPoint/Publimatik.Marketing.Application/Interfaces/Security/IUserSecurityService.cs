namespace Publimatik.Marketing.Application.Interfaces.Security;

/// <summary>
/// Interface pour la validation de sécurité des utilisateurs
/// </summary>
public interface IUserSecurityService
{
    /// <summary>
    /// Valide si un utilisateur peut être modifié par l'utilisateur courant
    /// </summary>
    /// <param name="currentUserId">ID de l'utilisateur courant</param>
    /// <param name="targetUserId">ID de l'utilisateur cible</param>
    /// <param name="currentUserRole">Rôle de l'utilisateur courant</param>
    /// <returns>True si l'opération est autorisée</returns>
    Task<bool> CanModifyUserAsync(Guid currentUserId, Guid targetUserId, string currentUserRole);

    /// <summary>
    /// Valide si un utilisateur peut assigner un rôle spécifique
    /// </summary>
    /// <param name="currentUserRole">Rôle de l'utilisateur courant</param>
    /// <param name="targetRole">Rôle à assigner</param>
    /// <returns>True si l'assignation est autorisée</returns>
    bool CanAssignRole(string currentUserRole, string targetRole);

    /// <summary>
    /// Vérifie si un utilisateur est verrouillé
    /// </summary>
    /// <param name="user">Utilisateur à vérifier</param>
    /// <returns>True si l'utilisateur est verrouillé</returns>
    bool IsUserLocked(Domain.Entities.User user);

    /// <summary>
    /// Incrémente les tentatives de connexion échouées
    /// </summary>
    /// <param name="userId">ID de l'utilisateur</param>
    /// <returns>True si l'utilisateur a été verrouillé</returns>
    Task<bool> IncrementFailedLoginAttemptsAsync(Guid userId);

    /// <summary>
    /// Réinitialise les tentatives de connexion échouées
    /// </summary>
    /// <param name="userId">ID de l'utilisateur</param>
    Task ResetFailedLoginAttemptsAsync(Guid userId);

    /// <summary>
    /// Génère un SecurityStamp unique
    /// </summary>
    /// <returns>SecurityStamp généré</returns>
    string GenerateSecurityStamp();
}
