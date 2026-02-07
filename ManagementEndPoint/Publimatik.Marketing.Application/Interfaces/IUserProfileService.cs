using Publimatik.Marketing.Application.DTOs.Multilingual;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Publimatik.Marketing.Application.Interfaces
{
    public interface IUserProfileService
    {
        // Profils utilisatUSs étendus
        Task<UserProfileDto?> GetByIdAsync(Guid id);
        Task<UserProfileDto?> GetByEmailAsync(string email);
        Task<List<UserProfileDto>> GetAllAsync(int page = 1, int pageSize = 10);
        Task<List<UserProfileDto>> GetByRoleAsync(Guid roleId, int page = 1, int pageSize = 10);
        Task<List<UserProfileDto>> GetByCompanyAsync(Guid companyId, int page = 1, int pageSize = 10);
        Task<List<UserProfileDto>> SearchAsync(string query, int page = 1, int pageSize = 10);

        Task<UserProfileDto> CreateAsync(CreateUserProfileDto dto);
        Task<UserProfileDto> UpdateAsync(Guid id, UpdateUserProfileDto dto);
        Task<UserProfileDto> UpdatePreferencesAsync(Guid id, UserPreferencesDto preferences);
        Task ActivateAsync(Guid id);
        Task DeactivateAsync(Guid id);
        Task DeleteAsync(Guid id);

        // Paramètres utilisatUS
        Task<Dictionary<string, string>> GetSettingsAsync(Guid userId, string? category = null);
        Task SetSettingAsync(Guid userId, string key, string value, string? category = null);
        Task DeleteSettingAsync(Guid userId, string key);

        // Tokens de confirmation
        Task<string> GenerateConfirmationTokenAsync(Guid userId, string type = "email_confirmation");
        Task<bool> ConfirmTokenAsync(string token);
        Task CleanupExpiredTokensAsync();

        // Statistiques
        Task<UserStatsDto> GetStatsAsync();
    }
}
