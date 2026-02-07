using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Posts;
using Publimatik.Marketing.Application.Services.Posts.DTOs;
using Publimatik.Marketing.Application.Services.Posts.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Interfaces;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using System.Text.RegularExpressions;
using System.Web;

namespace Publimatik.Marketing.Application.Services.Posts.Implementations;

/// <summary>
/// Implémentation simplifiée du service de sécurité des posts
/// </summary>
public class PostSecurityServiceSimple : IPostSecurityServiceSimple
{
    private readonly IPostRepository _postRepository;
    private readonly IUserRepository _userRepository;
    private readonly ILogger<PostSecurityServiceSimple> _logger;

    public PostSecurityServiceSimple(
        IPostRepository postRepository,
        IUserRepository userRepository,
        ILogger<PostSecurityServiceSimple> logger)
    {
        _postRepository = postRepository ?? throw new ArgumentNullException(nameof(postRepository));
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<bool> CanUserCreatePostAsync(Guid userId)
    {
        try
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null)
            {
                _logger.LogWarning("Tentative de création de post par un utilisateur inexistant: {UserId}", userId);
                return false;
            }

            // Vérifier si l'utilisateur est actif
            if (user.IsLocked || user.IsDeleted)
            {
                _logger.LogWarning("Tentative de création de post par un utilisateur inactif: {UserId}", userId);
                return false;
            }

            // Vérifier les permissions de base
            return await HasPermissionAsync(userId, "CREATE_POST");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification des permissions de création pour {UserId}", userId);
            return false;
        }
    }

    public async Task<bool> CanUserEditPostAsync(Guid userId, Guid postId)
    {
        try
        {
            var post = await _postRepository.GetByIdAsync(postId);
            if (post == null)
            {
                return false;
            }

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null || user.IsLocked || user.IsDeleted)
            {
                return false;
            }

            // L'utilisateur peut éditer ses propres posts ou s'il a les permissions admin
            if (post.UserId == userId)
            {
                return true;
            }

            return await HasPermissionAsync(userId, "EDIT_ALL_POSTS");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification des permissions d'édition pour {UserId} sur le post {PostId}", userId, postId);
            return false;
        }
    }

    public async Task<bool> CanUserDeletePostAsync(Guid userId, Guid postId)
    {
        try
        {
            var post = await _postRepository.GetByIdAsync(postId);
            if (post == null)
            {
                return false;
            }

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null || user.IsLocked || user.IsDeleted)
            {
                return false;
            }

            // Vérifier si le post peut être supprimé (pas encore publié)
            if (post.IsPublished && post.PublishedAt.HasValue)
            {
                // Seuls les admins peuvent supprimer des posts publiés
                return await HasPermissionAsync(userId, "DELETE_PUBLISHED_POSTS");
            }

            // L'utilisateur peut supprimer ses propres posts ou s'il a les permissions admin
            if (post.UserId == userId)
            {
                return true;
            }

            return await HasPermissionAsync(userId, "DELETE_ALL_POSTS");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification des permissions de suppression pour {UserId} sur le post {PostId}", userId, postId);
            return false;
        }
    }

    public async Task<bool> CanUserPublishPostAsync(Guid userId, Guid postId)
    {
        try
        {
            var post = await _postRepository.GetByIdAsync(postId);
            if (post == null)
            {
                return false;
            }

            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null || user.IsLocked || user.IsDeleted)
            {
                return false;
            }

            // Vérifier si le post est déjà publié
            if (post.IsPublished)
            {
                _logger.LogWarning("Tentative de publication d'un post déjà publié: {PostId}", postId);
                return false;
            }

            // L'utilisateur peut publier ses propres posts ou s'il a les permissions
            if (post.UserId == userId && await HasPermissionAsync(userId, "PUBLISH_OWN_POSTS"))
            {
                return true;
            }

            return await HasPermissionAsync(userId, "PUBLISH_ALL_POSTS");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification des permissions de publication pour {UserId} sur le post {PostId}", userId, postId);
            return false;
        }
    }

    public async Task<bool> HasPermissionAsync(Guid userId, string permission)
    {
        try
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null || user.IsLocked || user.IsDeleted)
            {
                return false;
            }

            // Simulation basique des permissions (à adapter selon votre système)
            var userPermissions = new Dictionary<string, bool>
            {
                ["CREATE_POST"] = true,
                ["PUBLISH_OWN_POSTS"] = true,
                ["EDIT_ALL_POSTS"] = user?.Role == "Admin" || user?.Role == "Manager",
                ["DELETE_ALL_POSTS"] = user?.Role == "Admin",
                ["DELETE_PUBLISHED_POSTS"] = user?.Role == "Admin",
                ["PUBLISH_ALL_POSTS"] = user?.Role == "Admin" || user?.Role == "Manager"
            };

            return userPermissions.GetValueOrDefault(permission, false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la vérification de la permission {Permission} pour {UserId}", permission, userId);
            return false;
        }
    }

    public async Task<string> SanitizeContentAsync(string content)
    {
        if (string.IsNullOrEmpty(content))
        {
            return content;
        }

        try
        {
            // Opération asynchrone simulée pour respecter la signature async
            await Task.CompletedTask;

            // Échapper les caractères HTML
            var sanitized = HttpUtility.HtmlEncode(content);

            // Supprimer les scripts potentiellement dangereux
            sanitized = Regex.Replace(sanitized, @"<script[^>]*>.*?</script>", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            sanitized = Regex.Replace(sanitized, @"javascript:", "", RegexOptions.IgnoreCase);
            sanitized = Regex.Replace(sanitized, @"on\w+\s*=", "", RegexOptions.IgnoreCase);

            // Nettoyer les caractères de contrôle
            sanitized = Regex.Replace(sanitized, @"[\x00-\x08\x0B\x0C\x0E-\x1F\x7F]", "");

            // Limiter les caractères spéciaux répétitifs
            sanitized = Regex.Replace(sanitized, @"(.)\1{10,}", m => new string(m.Groups[1].Value[0], 10));

            // Nettoyer les espaces multiples
            sanitized = Regex.Replace(sanitized, @"\s+", " ").Trim();

            _logger.LogDebug("Contenu sanitisé. Longueur originale: {Original}, après sanitisation: {Sanitized}", 
                content.Length, sanitized.Length);

            return sanitized;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la sanitisation du contenu");
            return content; // Retourner le contenu original en cas d'erreur
        }
    }
}
