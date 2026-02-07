namespace Publimatik.Marketing.Application.Services.Posts.DTOs;

/// <summary>
/// Critères de recherche pour les posts dans les services
/// </summary>
public record PostSearchCriteria
{
    public string? Status { get; set; }
    public string? Platform { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Search { get; set; }
    public List<string>? Tags { get; set; }
    public string? SortBy { get; set; } = "created";
    public string? SortDirection { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public Guid? UserId { get; set; }
}