using Publimatik.Marketing.Application.DTOs.Posts;
using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Application.Services.Posts.Interfaces
{
    /// <summary>
    /// Gestionnaire de workflow des posts - Responsabilité unique de gestion des états
    /// </summary>
    public interface IPostWorkflowService
    {
        /// <summary>
        /// Détermine le statut initial d'un post
        /// </summary>
        string DetermineInitialStatus(string action, DateTime? scheduledFor);
    
        /// <summary>
        /// Détermine le statut d'un post basé sur les dates
        /// </summary>
        string DeterminePostStatus(DateTime? scheduledDate, DateTime? scheduledFor);
    
        /// <summary>
        /// Traite l'action post-création
        /// </summary>
        Task ProcessPostActionAsync(Post post, string action);
    
        /// <summary>
        /// Gère la transition d'état du post
        /// </summary>
        Task<bool> TransitionPostStatusAsync(Guid postId, string fromStatus, string toStatus);
    
        /// <summary>
        /// Vérifie si une transition d'état est valide
        /// </summary>
        bool IsValidStatusTransition(string fromStatus, string toStatus);
    
        /// <summary>
        /// Gère les retry automatiques
        /// </summary>
        Task HandlePostRetryAsync(Guid postId, string error);
    }
}
