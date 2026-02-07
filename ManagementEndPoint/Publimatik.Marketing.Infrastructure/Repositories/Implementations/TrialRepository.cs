using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations
{
    public class TrialRepository : GenericRepository<Trial>, ITrialRepository
    {
        public TrialRepository(PublimatikDbContext context) : base(context)
        {
        }

        public async Task<Trial?> GetActiveTrialAsync(Guid userId)
        {
            var currentDate = DateTime.UtcNow;
            
            return await _context.Set<Trial>()
                .Where(t => t.UserId == userId 
                    && t.StartDate <= currentDate 
                    && t.EndDate >= currentDate 
                    && t.ConvertedAt == null)
                .OrderByDescending(t => t.StartDate)
                .FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<Trial>> GetActiveTrialsExpiringBeforeAsync(DateTime expirationDate)
        {
            var currentDate = DateTime.UtcNow;
            
            return await _context.Set<Trial>()
                .Where(t => t.StartDate <= currentDate 
                    && t.EndDate >= currentDate 
                    && t.EndDate < expirationDate 
                    && t.ConvertedAt == null)
                .OrderBy(t => t.EndDate)
                .ToListAsync();
        }

        public async Task<Trial?> GetTrialByUserAndPlanAsync(Guid userId, Guid planId)
        {
            return await _context.Set<Trial>()
                .Where(t => t.UserId == userId && t.PlanId == planId)
                .OrderByDescending(t => t.StartDate)
                .FirstOrDefaultAsync();
        }

        public async Task<List<Trial>> GetTrialHistoryAsync(Guid userId)
        {
            return await _context.Set<Trial>()
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.StartDate)
                .ToListAsync();
        }

        public async Task<List<Trial>> GetTrialsByPlanAsync(Guid planId)
        {
            return await _context.Set<Trial>()
                .Where(t => t.PlanId == planId)
                .OrderByDescending(t => t.StartDate)
                .ToListAsync();
        }

        public async Task<List<Trial>> GetTrialsInPeriodAsync(DateTime startDate, DateTime endDate)
        {
            return await _context.Set<Trial>()
                .Where(t => (t.StartDate >= startDate && t.StartDate <= endDate) 
                    || (t.EndDate >= startDate && t.EndDate <= endDate)
                    || (t.StartDate <= startDate && t.EndDate >= endDate))
                .OrderBy(t => t.StartDate)
                .ToListAsync();
        }
    }
}
