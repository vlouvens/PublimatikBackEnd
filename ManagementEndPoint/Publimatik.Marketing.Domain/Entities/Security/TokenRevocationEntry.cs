namespace Publimatik.Marketing.Domain.Entities.Security;

public class TokenRevocationEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string TokenHash { get; set; } = string.Empty; // hash du token complet ou JTI
    public string? Jti { get; set; }
    public Guid? UserId { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public DateTime RevokedAtUtc { get; set; } = DateTime.UtcNow;
    public string? Reason { get; set; }
}
