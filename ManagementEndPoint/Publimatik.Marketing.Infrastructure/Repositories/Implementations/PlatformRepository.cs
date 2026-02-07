using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations
{
    public class PlatformRepository : GenericRepository<Platform>, IPlatformRepository
    {
        public PlatformRepository(PublimatikDbContext context) : base(context)
        {
        }

        public async Task<Guid> GetByNameAsync(string platformName)
        {
            var platform = await _context.Set<Platform>()
                .FirstOrDefaultAsync(p => p.Name == platformName);

            if (platform == null)
            {
                throw new KeyNotFoundException($"Platform with name '{platformName}' not found.");
            }

            return platform.Id;
        }
    }
}
