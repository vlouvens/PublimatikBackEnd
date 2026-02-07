namespace Publimatik.Marketing.Application.DTOs.Ideas;

public record ContentIdeaDto(
    Guid Id,
    string Title,
    string Description,
    string Category,
    string Content,
    string[] Tags,
    DateTime CreatedAt);

public record GenerateIdeasRequest(
    string? Industry,
    string? BusinessType,
    string? TargetAudience,
    int Count = 5);

public record GenerateIdeasResponse(
    IEnumerable<ContentIdeaDto> Ideas,
    int TotalGenerated);