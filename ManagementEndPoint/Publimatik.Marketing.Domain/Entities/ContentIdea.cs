namespace Publimatik.Marketing.Domain.Entities;

public class ContentIdea
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; } // Ajout de la propriété UserId
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty; // Ajout de la propriété Topic
    public string Status { get; set; } = "Pending"; // Ajout de la propriété Status
    public string Category { get; set; } = string.Empty; // Promotion, Educational, Engagement, etc.
    public string Content { get; set; } = string.Empty;
    public string[] Tags { get; set; } = Array.Empty<string>();
    public bool IsUsed { get; set; } = false;
    public bool IsActive { get; set; } = true; // Ajout de la propriété manquante
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow; // Ajout de la propriété manquante
    
    // Navigation properties
    public User User { get; set; } = null!; // Ajout de la propriété de navigation User
}