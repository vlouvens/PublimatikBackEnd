using Publimatik.Marketing.Application.DTOs.Multilingual;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Publimatik.Marketing.Application.Interfaces
{

    public interface ICompanyService
    {
        Task<List<CompanyDto>> GetAllAsync(int page = 1, int pageSize = 10);
        Task<CompanyDto?> GetByIdAsync(Guid id);
        Task<CompanyDto?> GetBySlugAsync(string slug);
        Task<List<CompanyDto>> SearchAsync(string query, int page = 1, int pageSize = 10);

        Task<CompanyDto> CreateAsync(CreateCompanyDto dto);
        Task<CompanyDto> UpdateAsync(Guid id, UpdateCompanyDto dto);
        Task DeleteAsync(Guid id);

        // Activités de l'entreprise
        Task AddActivityAsync(Guid companyId, string type, string? description = null, object? metadata = null);
        Task<List<CompanyActivityDto>> GetActivitiesAsync(Guid companyId, int page = 1, int pageSize = 10);

        // Préférences marketing
        Task<MarketingPreferencesDto?> GetMarketingPreferencesAsync(Guid companyId);
        Task<MarketingPreferencesDto> UpdateMarketingPreferencesAsync(Guid companyId, UpdateMarketingPreferencesDto dto);
    }
}
