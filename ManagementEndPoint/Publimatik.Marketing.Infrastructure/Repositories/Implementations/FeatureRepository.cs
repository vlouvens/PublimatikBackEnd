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
    public class FeatureRepository : GenericRepository<Feature>, IFeatureRepository
    {
        public FeatureRepository(PublimatikDbContext context) : base(context)
        {
        }

        public Task<Feature?> GetByPlanAndFeatureNameAsync(Guid planId, string featureName)
        {
            throw new NotImplementedException();
        }

        public Task<List<Feature>> GetByPlanIdAsync(Guid planId)
        {
            throw new NotImplementedException();
        }
    }
}
