using Publimatik.Marketing.Application.DTOs.Posts;

namespace Publimatik.Marketing.Application.Services.Posts.Interfaces;

/// <summary>
/// Service de validation des posts - Responsabilité unique de validation
/// </summary>
public interface IPostValidationService
{
    /// <summary>
    /// Valide les limites utilisateur
    /// </summary>
    Task<bool> ValidateUserPostLimitAsync(Guid userId);
    
    /// <summary>
    /// Valide le contenu du post
    /// </summary>
    bool ValidatePostContent(string title, string content);    
    
    /// <summary>
    /// Valide la date de programmation
    /// </summary>
    bool ValidateScheduledDate(DateTime? scheduledDate, DateTime? scheduledFor);
    
    /// <summary>
    /// Valide les limites d'abonnement utilisateur
    /// </summary>
    Task<bool> ValidateUserPlanLimitsAsync(Guid userId, CreatePostRequest request);
    
    /// <summary>
    /// Valide si un post peut être modifié
    /// </summary>
    bool CanPostBeModified(string status, bool isPublished);
    
    /// <summary>
    /// Valide si un post peut être publié
    /// </summary>
    bool CanPostBePublished(string status, bool isPublished);
    
    /// <summary>
    /// Valide si un post peut être programmé
    /// </summary>
    bool CanPostBeScheduled(string status, bool isPublished);
}
