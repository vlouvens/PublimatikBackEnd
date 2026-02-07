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
    public class SubscriptionPlanRepository : GenericRepository<SubscriptionPlan>, ISubscriptionPlanRepository
    {
        public SubscriptionPlanRepository(PublimatikDbContext context) : base(context)
        {
        }

        public Task<List<SubscriptionPlan>> GetActiveAsync()
        {
            throw new NotImplementedException();
        }
    }
}
