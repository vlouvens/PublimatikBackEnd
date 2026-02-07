using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Application.DTOs.Common;
using Publimatik.Marketing.Application.DTOs.Settings;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Application.Services;

public class AppSettingsService : IAppSettingsService
{
    private readonly PublimatikDbContext _ctx;

    public AppSettingsService(PublimatikDbContext ctx)
    {
        _ctx = ctx;
    }

    public async Task<AppSettingDto?> GetAsync(string key, bool includeSensitive = false)
    {
        var entity = await _ctx.AppSettings
            .Include(a => a.Translations)
            .FirstOrDefaultAsync(a => a.Key == key);
        if (entity == null) return null;
        return Map(entity, includeSensitive);
    }

    public async Task<IEnumerable<AppSettingDto>> GetAllAsync(string? category = null, bool includeSensitive = false)
    {
        var query = _ctx.AppSettings.AsQueryable();
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(a => a.Category == category);
        var list = await query.Include(a => a.Translations).OrderBy(a => a.Key).ToListAsync();
        return list.Select(a => Map(a, includeSensitive));
    }

    public async Task<PagedResult<AppSettingDto>> SearchAsync(string? search, string? category, int page, int pageSize, bool includeSensitive = false)
    {
        var query = _ctx.AppSettings.AsQueryable();
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(a => a.Category == category);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(a => a.Key.Contains(search) || (a.Value != null && a.Value.Contains(search)) || (a.Tags != null && a.Tags.Contains(search)));
        var total = await query.CountAsync();
        var items = await query
            .Include(a => a.Translations)
            .OrderBy(a => a.Key)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        return new PagedResult<AppSettingDto>
        {
            Items = items.Select(a => Map(a, includeSensitive)).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<AppSettingDto> CreateAsync(CreateAppSettingDto dto, Guid userId, string? ip = null, string? userAgent = null, string? reason = null)
    {
        var existing = await _ctx.AppSettings.AnyAsync(a => a.Key == dto.Key);
        if (existing) throw new InvalidOperationException($"AppSetting {dto.Key} existe déjà");
        var entity = new AppSetting
        {
            Key = dto.Key,
            Type = dto.Type,
            Category = dto.Category,
            Value = dto.Value,
            IsPublic = dto.IsPublic,
            IsSensitive = dto.IsSensitive,
            IsEncrypted = dto.IsEncrypted,
            DefaultValue = dto.DefaultValue,
            Constraints = dto.Constraints,
            Tags = dto.Tags != null ? System.Text.Json.JsonSerializer.Serialize(dto.Tags) : null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedByUserId = userId,
            UpdatedByUserId = userId
        };
        if (dto.Translations != null)
        {
            foreach (var tr in dto.Translations)
            {
                entity.Translations.Add(new AppSettingTranslation
                {
                    SettingKey = dto.Key,
                    Locale = tr.Locale,
                    Label = tr.Label,
                    Description = tr.Description,
                    HelpText = tr.HelpText
                });
            }
        }
        _ctx.AppSettings.Add(entity);
        await _ctx.SaveChangesAsync();
        await AddAudit(entity.Key, null, entity.Value ?? string.Empty, userId, ip, userAgent, reason);
        return Map(entity, includeSensitive: true);
    }

    public async Task<AppSettingDto?> UpdateAsync(string key, UpdateAppSettingDto dto, Guid userId, string? ip = null, string? userAgent = null, string? reason = null)
    {
        var entity = await _ctx.AppSettings.Include(a => a.Translations).FirstOrDefaultAsync(a => a.Key == key);
        if (entity == null) return null;
        string? oldValue = entity.Value;
        if (dto.Value != null) entity.Value = dto.Value;
        if (dto.IsPublic.HasValue) entity.IsPublic = dto.IsPublic.Value;
        if (dto.IsSensitive.HasValue) entity.IsSensitive = dto.IsSensitive.Value;
        if (dto.IsEncrypted.HasValue) entity.IsEncrypted = dto.IsEncrypted.Value;
        if (dto.DefaultValue != null) entity.DefaultValue = dto.DefaultValue;
        if (dto.Constraints != null) entity.Constraints = dto.Constraints;
        if (dto.Tags != null) entity.Tags = System.Text.Json.JsonSerializer.Serialize(dto.Tags);
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedByUserId = userId;
        if (dto.Translations != null)
        {
            // Replace strategy per locale
            var existingLocales = entity.Translations.ToDictionary(t => t.Locale);
            foreach (var tr in dto.Translations)
            {
                if (existingLocales.TryGetValue(tr.Locale, out var existingTr))
                {
                    existingTr.Label = tr.Label;
                    existingTr.Description = tr.Description;
                    existingTr.HelpText = tr.HelpText;
                    existingTr.UpdatedAt = DateTime.UtcNow;
                }
                else
                {
                    entity.Translations.Add(new AppSettingTranslation
                    {
                        SettingKey = entity.Key,
                        Locale = tr.Locale,
                        Label = tr.Label,
                        Description = tr.Description,
                        HelpText = tr.HelpText
                    });
                }
            }
        }
        await _ctx.SaveChangesAsync();
        if (dto.Value != null && dto.Value != oldValue)
        {
            await AddAudit(entity.Key, oldValue, entity.Value ?? string.Empty, userId, ip, userAgent, reason);
        }
        return Map(entity, includeSensitive: true);
    }

    public async Task<bool> DeleteAsync(string key, Guid userId, string? ip = null, string? userAgent = null, string? reason = null)
    {
        var entity = await _ctx.AppSettings.FirstOrDefaultAsync(a => a.Key == key);
        if (entity == null) return false;
        string oldValue = entity.Value ?? string.Empty;
        _ctx.AppSettings.Remove(entity);
        await _ctx.SaveChangesAsync();
        await AddAudit(key, oldValue, string.Empty, userId, ip, userAgent, reason ?? "delete");
        return true;
    }

    public async Task<IEnumerable<SettingsAuditDto>> GetHistoryAsync(string key, int take = 50)
    {
        var audits = await _ctx.SettingsAudits
            .Where(a => a.SettingKey == key)
            .OrderByDescending(a => a.CreatedAt)
            .Take(take)
            .ToListAsync();
        return audits.Select(a => new SettingsAuditDto
        {
            Id = a.Id,
            SettingKey = a.SettingKey,
            OldValue = a.OldValue,
            NewValue = a.NewValue,
            ChangedByUserId = a.ChangedByUserId,
            IpAddress = a.IpAddress,
            UserAgent = a.UserAgent,
            Reason = a.Reason,
            CreatedAt = a.CreatedAt
        });
    }

    public async Task<AppSettingDto?> ResetAsync(string key, Guid userId, string? ip = null, string? userAgent = null, string? reason = null)
    {
        var entity = await _ctx.AppSettings.FirstOrDefaultAsync(a => a.Key == key);
        if (entity == null) return null;
        var oldValue = entity.Value;
        entity.Value = entity.DefaultValue;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedByUserId = userId;
        await _ctx.SaveChangesAsync();
        await AddAudit(key, oldValue, entity.Value ?? string.Empty, userId, ip, userAgent, reason ?? "reset");
        return Map(entity, includeSensitive: true);
    }

    public async Task<int> BulkImportAsync(IEnumerable<CreateAppSettingDto> settings, Guid userId, bool overwriteExisting = false)
    {
        int count = 0;
        foreach (var dto in settings)
        {
            var existing = await _ctx.AppSettings.Include(a => a.Translations).FirstOrDefaultAsync(a => a.Key == dto.Key);
            if (existing != null)
            {
                if (!overwriteExisting) continue;
                string? oldValue = existing.Value;
                existing.Value = dto.Value;
                existing.Category = dto.Category;
                existing.IsPublic = dto.IsPublic;
                existing.IsSensitive = dto.IsSensitive;
                existing.IsEncrypted = dto.IsEncrypted;
                existing.DefaultValue = dto.DefaultValue;
                existing.Constraints = dto.Constraints;
                existing.Tags = dto.Tags != null ? System.Text.Json.JsonSerializer.Serialize(dto.Tags) : null;
                existing.UpdatedAt = DateTime.UtcNow;
                existing.UpdatedByUserId = userId;
                await AddAudit(existing.Key, oldValue, existing.Value ?? string.Empty, userId, null, null, "bulk-overwrite");
            }
            else
            {
                var entity = new AppSetting
                {
                    Key = dto.Key,
                    Type = dto.Type,
                    Category = dto.Category,
                    Value = dto.Value,
                    IsPublic = dto.IsPublic,
                    IsSensitive = dto.IsSensitive,
                    IsEncrypted = dto.IsEncrypted,
                    DefaultValue = dto.DefaultValue,
                    Constraints = dto.Constraints,
                    Tags = dto.Tags != null ? System.Text.Json.JsonSerializer.Serialize(dto.Tags) : null,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    CreatedByUserId = userId,
                    UpdatedByUserId = userId
                };
                if (dto.Translations != null)
                {
                    foreach (var tr in dto.Translations)
                    {
                        entity.Translations.Add(new AppSettingTranslation
                        {
                            SettingKey = dto.Key,
                            Locale = tr.Locale,
                            Label = tr.Label,
                            Description = tr.Description,
                            HelpText = tr.HelpText
                        });
                    }
                }
                _ctx.AppSettings.Add(entity);
                await AddAudit(entity.Key, null, entity.Value ?? string.Empty, userId, null, null, "bulk-create");
            }
            count++;
        }
        await _ctx.SaveChangesAsync();
        return count;
    }

    private AppSettingDto Map(AppSetting e, bool includeSensitive)
    {
        return new AppSettingDto
        {
            Key = e.Key,
            Value = (!e.IsSensitive || includeSensitive) ? e.Value : null,
            Type = e.Type,
            Category = e.Category,
            IsPublic = e.IsPublic,
            IsSensitive = e.IsSensitive,
            IsEncrypted = e.IsEncrypted,
            DefaultValue = e.DefaultValue,
            Constraints = e.Constraints,
            Tags = e.Tags != null ? System.Text.Json.JsonSerializer.Deserialize<IEnumerable<string>>(e.Tags) : null,
            CreatedAt = e.CreatedAt,
            UpdatedAt = e.UpdatedAt,
            Translations = e.Translations.Select(t => new AppSettingTranslationDto
            {
                Locale = t.Locale,
                Label = t.Label,
                Description = t.Description,
                HelpText = t.HelpText
            }).ToList()
        };
    }

    private async Task AddAudit(string key, string? oldValue, string newValue, Guid userId, string? ip, string? userAgent, string? reason)
    {
        _ctx.SettingsAudits.Add(new SettingsAudit
        {
            SettingKey = key,
            OldValue = oldValue,
            NewValue = newValue,
            ChangedByUserId = userId,
            IpAddress = ip,
            UserAgent = userAgent,
            Reason = reason,
            CreatedAt = DateTime.UtcNow
        });
        await _ctx.SaveChangesAsync();
    }
}
