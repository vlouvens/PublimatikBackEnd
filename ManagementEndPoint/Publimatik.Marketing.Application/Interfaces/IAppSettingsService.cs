using Publimatik.Marketing.Application.DTOs.Settings;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Application.DTOs.Common;

namespace Publimatik.Marketing.Application.Interfaces;

public interface IAppSettingsService
{
    Task<AppSettingDto?> GetAsync(string key, bool includeSensitive = false);
    Task<IEnumerable<AppSettingDto>> GetAllAsync(string? category = null, bool includeSensitive = false);
    Task<PagedResult<AppSettingDto>> SearchAsync(string? search, string? category, int page, int pageSize, bool includeSensitive = false);
    Task<AppSettingDto> CreateAsync(CreateAppSettingDto dto, Guid userId, string? ip = null, string? userAgent = null, string? reason = null);
    Task<AppSettingDto?> UpdateAsync(string key, UpdateAppSettingDto dto, Guid userId, string? ip = null, string? userAgent = null, string? reason = null);
    Task<bool> DeleteAsync(string key, Guid userId, string? ip = null, string? userAgent = null, string? reason = null);
    Task<IEnumerable<SettingsAuditDto>> GetHistoryAsync(string key, int take = 50);
    Task<AppSettingDto?> ResetAsync(string key, Guid userId, string? ip = null, string? userAgent = null, string? reason = null);
    Task<int> BulkImportAsync(IEnumerable<CreateAppSettingDto> settings, Guid userId, bool overwriteExisting = false);
}
