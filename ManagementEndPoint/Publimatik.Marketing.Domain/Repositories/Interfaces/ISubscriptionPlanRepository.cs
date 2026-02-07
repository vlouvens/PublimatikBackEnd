using Publimatik.Marketing.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces
{

    /// <summary>
    /// Repository pour les plans d'abonnement
    /// </summary>
    public interface ISubscriptionPlanRepository : IGenericRepository<SubscriptionPlan>
    {
        Task<List<SubscriptionPlan>> GetActiveAsync();
        Task<SubscriptionPlan?> GetByIdAsync(Guid planId);
    }
}
