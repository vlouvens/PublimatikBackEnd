using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

public interface ISocialMediaAccountRepository : IGenericRepository<SocialMediaAccount>
{
    Task<IEnumerable<SocialMediaAccount>> GetByUserIdAsync(Guid userId);
    Task<SocialMediaAccount?> GetByUserAndPlatformAsync(Guid userId, string platform);
    Task<IEnumerable<SocialMediaAccount>> GetExpiredTokensAsync();
    Task<bool> UpdateTokenAsync(Guid accountId, string accessToken, string refreshToken, DateTime expiresAt);
}