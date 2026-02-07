using Microsoft.EntityFrameworkCore.Storage;
using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces
{
    public interface ISubscriptionRepository : IGenericRepository<Subscription>
    {
        Task<Subscription?> GetByUserIdAsync(Guid userId);
        Task<Subscription?> GetByStripeSubscriptionIdAsync(string stripeSubscriptionId);
        Task<IEnumerable<Subscription>> GetExpiredSubscriptionsAsync();
        Task<IEnumerable<Subscription>> GetActiveSubscriptionsAsync();
        Task<Subscription?> GetActiveSubscriptionByUserIdAsync(Guid userId);
        Task<int> GetActiveSubscriptionsAtDateAsync(DateTime date);
        Task<IDbContextTransaction> BeginTransactionAsync();
        Task<List<Subscription>> GetSubscriptionsInPeriodAsync(DateTime startDate, DateTime endDate);
    }
}