using Publimatik.Marketing.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces
{
    /// <summary>
    /// Repository pour les périodes d'essai
    /// </summary>
    public interface ITrialRepository : IGenericRepository<Trial>
    {
        Task<Trial?> GetActiveTrialAsync(Guid userId);
        Task<Trial?> GetTrialByUserAndPlanAsync(Guid userId, Guid planId);
        Task<List<Trial>> GetTrialHistoryAsync(Guid userId);
        Task<List<Trial>> GetTrialsInPeriodAsync(DateTime startDate, DateTime endDate);
        Task<List<Trial>> GetTrialsByPlanAsync(Guid planId);
        Task<IEnumerable<Trial>> GetActiveTrialsExpiringBeforeAsync(DateTime expirationDate);
    }
}
