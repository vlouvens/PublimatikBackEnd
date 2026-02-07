using Publimatik.Marketing.Application.DTOs.Posts;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.Services.Posts.DTOs;

namespace Publimatik.Marketing.Application.Services.Posts.Interfaces;

/// <summary>
/// Service de commandes CRUD - Responsabilité unique des opérations d'écriture
/// </summary>
public interface IPostCommandService
{
    /// <summary>
    /// Crée un nouveau post
    /// </summary>
    Task<PostDto> CreatePostAsync(Guid userId, CreatePostDto request);
    
    /// <summary>
    /// Met à jour un post existant
    /// </summary>
    Task<PostDto?> UpdatePostAsync(Guid id, Guid userId, UpdatePostRequest request);
    
    /// <summary>
    /// Supprime un post
    /// </summary>
    Task<bool> DeletePostAsync(Guid id, Guid userId);
    
    /// <summary>
    /// Duplique un post
    /// </summary>
    Task<PostDto?> DuplicatePostAsync(Guid id, Guid userId, string newTitle);
    
    /// <summary>
    /// Annule la programmation d'un post
    /// </summary>
    Task<bool> CancelScheduledPostAsync(Guid id, Guid userId);
    
    /// <summary>
    /// Approuve un post en attente
    /// </summary>
    Task<bool> ApprovePostAsync(Guid id, Guid userId, string? approverNotes = null);
    
    /// <summary>
    /// Rejette un post en attente
    /// </summary>
    Task<bool> RejectPostAsync(Guid id, Guid userId, string rejectionReason);
    
    /// <summary>
    /// Archive un post
    /// </summary>
    Task<bool> ArchivePostAsync(Guid id, Guid userId);
    
    /// <summary>
    /// Restaure un post archivé
    /// </summary>
    Task<bool> RestorePostAsync(Guid id, Guid userId);
}
