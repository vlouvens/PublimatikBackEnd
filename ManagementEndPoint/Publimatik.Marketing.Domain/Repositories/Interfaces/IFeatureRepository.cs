using Publimatik.Marketing.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces
{
    /// <summary>
    /// Repository pour les fonctionnalités des plans
    /// </summary>
    public interface IFeatureRepository : IGenericRepository<Feature>
    {
        Task<List<Feature>> GetByPlanIdAsync(Guid planId);
        Task<Feature?> GetByPlanAndFeatureNameAsync(Guid planId, string featureName);
    }
}
