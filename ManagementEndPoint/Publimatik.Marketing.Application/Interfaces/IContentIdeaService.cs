using Publimatik.Marketing.Application.DTOs.Ideas;

namespace Publimatik.Marketing.Application.Interfaces;

public interface IContentIdeaService
{
    Task<GenerateIdeasResponse> GenerateIdeasAsync(GenerateIdeasRequest request);
    Task<IEnumerable<ContentIdeaDto>> GetSavedIdeasAsync();
    Task<bool> MarkIdeaAsUsedAsync(Guid ideaId);
}