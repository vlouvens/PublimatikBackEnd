using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

public class SocialMediaAccountRepository : GenericRepository<SocialMediaAccount>, ISocialMediaAccountRepository
{
    public SocialMediaAccountRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<SocialMediaAccount>> GetByUserIdAsync(Guid userId)
    {
        return await _context.SocialMediaAccounts
            .Where(a => a.UserId == userId)
            .OrderBy(a => a.Platform)
            .ToListAsync();
    }

    public async Task<SocialMediaAccount?> GetByUserAndPlatformAsync(Guid userId, string platform)
    {
        return await _context.SocialMediaAccounts
            .FirstOrDefaultAsync(a => a.UserId == userId && a.Platform == platform);
    }

    public async Task<IEnumerable<SocialMediaAccount>> GetExpiredTokensAsync()
    {
        var now = DateTime.UtcNow;
        return await _context.SocialMediaAccounts
            .Where(a => a.IsActive && a.TokenExpiresAt <= now.AddDays(1)) // Tokens expiring within 24 hours
            .ToListAsync();
    }

    public async Task<bool> UpdateTokenAsync(Guid accountId, string accessToken, string refreshToken, DateTime expiresAt)
    {
        var account = await GetByIdAsync(accountId);
        if (account == null) return false;

        account.AccessToken = accessToken;
        account.RefreshToken = refreshToken;
        account.TokenExpiresAt = expiresAt;
        account.UpdatedAt = DateTime.UtcNow;

        await UpdateAsync(account);
        return true;
    }
}