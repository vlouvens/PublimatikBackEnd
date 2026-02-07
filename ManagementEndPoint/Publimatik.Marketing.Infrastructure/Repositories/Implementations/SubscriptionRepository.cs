using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations
{
    public class SubscriptionRepository : GenericRepository<Subscription>, ISubscriptionRepository
    {
        public SubscriptionRepository(PublimatikDbContext context) : base(context)
        {
        }

        public async Task<Subscription?> GetByUserIdAsync(Guid userId)
        {
            return await _dbSet
                .Include(s => s.User)
                .FirstOrDefaultAsync(s => s.UserId == userId);
        }

        public async Task<Subscription?> GetByStripeSubscriptionIdAsync(string stripeSubscriptionId)
        {
            return await _dbSet
                .Include(s => s.User)
                .FirstOrDefaultAsync(s => s.StripeSubscriptionId == stripeSubscriptionId);
        }

        public async Task<IEnumerable<Subscription>> GetExpiredSubscriptionsAsync()
        {
            return await _dbSet
                .Include(s => s.User)
                .Where(s => s.EndDate <= DateTime.UtcNow &&
                           (s.Status == "Active" || s.Status == "Trial"))
                .ToListAsync();
        }

        public async Task<IEnumerable<Subscription>> GetActiveSubscriptionsAsync()
        {
            return await _dbSet
                .Include(s => s.User)
                .Where(s => s.Status == "Active" || s.Status == "Trial")
                .ToListAsync();
        }

        public async Task<Subscription?> GetActiveSubscriptionByUserIdAsync(Guid userId)
        {
            return await _dbSet
                .Include(s => s.User)
                .Where(s => s.UserId == userId &&
                           (s.Status == "Active" || s.Status == "Trial") &&
                           s.EndDate > DateTime.UtcNow)
                .OrderByDescending(s => s.EndDate)
                .FirstOrDefaultAsync();
        }

        public async Task<int> GetActiveSubscriptionsAtDateAsync(string month)
        {
            if (!DateTime.TryParseExact(month, "yyyy-MM", null, System.Globalization.DateTimeStyles.None, out var targetDate))
            {
                throw new ArgumentException("Month should be in format 'yyyy-MM'", nameof(month));
            }

            var startOfMonth = new DateTime(targetDate.Year, targetDate.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var endOfMonth = startOfMonth.AddMonths(1).AddSeconds(-1);

            return await _dbSet
                .Where(s => (s.Status == "Active" || s.Status == "Trial") &&
                           s.StartDate <= endOfMonth &&
                           s.EndDate >= startOfMonth)
                .CountAsync();
        }

        public async Task<IDbContextTransaction> BeginTransactionAsync()
        {
            if (_context.Database.CurrentTransaction != null)
            {
                throw new InvalidOperationException("Une transaction est déjà en cours.");
            }

            return await _context.Database.BeginTransactionAsync();
        }

        public async Task<int> GetActiveSubscriptionsAtDateAsync(DateTime date)
        {
            var dateUtc = date.ToUniversalTime();

            return await _dbSet
                .Where(s => (s.Status == "Active" || s.Status == "Trial") &&
                           s.StartDate <= dateUtc &&
                           (s.EndDate == null || s.EndDate >= dateUtc))
                .CountAsync();
        }

        public async Task<List<Subscription>> GetSubscriptionsInPeriodAsync(DateTime startDate, DateTime endDate)
        {
            var startDateUtc = startDate.ToUniversalTime();
            var endDateUtc = endDate.ToUniversalTime();

            if (startDateUtc > endDateUtc)
            {
                throw new ArgumentException("La date de début doit être antérieure à la date de fin.", nameof(startDate));
            }

            return await _dbSet
                .Include(s => s.User)
                .Where(s => s.StartDate <= endDateUtc &&
                           (s.EndDate == null || s.EndDate >= startDateUtc))
                .OrderBy(s => s.StartDate)
                .ToListAsync();
        }
    }
}