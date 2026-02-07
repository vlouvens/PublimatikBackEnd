using Publimatik.Marketing.Application.DTOs.Posts;
using Publimatik.Marketing.Application.Services.Posts.DTOs;
using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Application.Services.Posts.Interfaces;

/// <summary>
/// Version simplifiée de l'interface de sécurité
/// </summary>
public interface IPostSecurityServiceSimple
{
    Task<bool> CanUserCreatePostAsync(Guid userId);
    Task<bool> CanUserEditPostAsync(Guid userId, Guid postId);
    Task<bool> CanUserDeletePostAsync(Guid userId, Guid postId);
    Task<bool> CanUserPublishPostAsync(Guid userId, Guid postId);
    Task<bool> HasPermissionAsync(Guid userId, string permission);
    Task<string> SanitizeContentAsync(string content);
}
