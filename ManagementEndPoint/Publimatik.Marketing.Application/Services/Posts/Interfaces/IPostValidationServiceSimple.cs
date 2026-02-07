using Publimatik.Marketing.Application.DTOs.Posts;
using Publimatik.Marketing.Application.Services.Posts.DTOs;
using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Application.Services.Posts.Interfaces;

/// <summary>
/// Version simplifiée de l'interface de validation
/// </summary>
public interface IPostValidationServiceSimple
{
    Task ValidateUserPostLimitsAsync(Guid userId);
    Task ValidateSchedulingAsync(DateTime scheduledFor);
    Task<ValidationResult> ValidateForPublishingAsync(Post post);
    Task ValidateContentSecurityAsync(string content);
}
