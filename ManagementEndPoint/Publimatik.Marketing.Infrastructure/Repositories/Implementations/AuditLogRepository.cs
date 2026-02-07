using Microsoft.EntityFrameworkCore;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

/// <summary>
/// Repository pour la gestion des logs d'audit avec fonctionnalités avancées
/// </summary>
public class AuditLogRepository : GenericRepository<AuditLog>, IAuditLogRepository
{
    public AuditLogRepository(PublimatikDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<AuditLog>> GetPagedAsync(int page, int pageSize)
    {
        return await _dbSet
            .Include(al => al.User)
            .OrderByDescending(al => al.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    public async Task<IEnumerable<AuditLog>> GetAuditLogsAsync(
        int page,
        int pageSize,
        Guid? userId = null,
        string? action = null,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        var query = _dbSet.Include(al => al.User).AsQueryable();

        if (userId.HasValue)
            query = query.Where(al => al.UserId == userId.Value);

        if (!string.IsNullOrEmpty(action))
            query = query.Where(al => al.Action.Contains(action));

        if (fromDate.HasValue)
            query = query.Where(al => al.CreatedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(al => al.CreatedAt <= toDate.Value);

        return await query
            .OrderByDescending(al => al.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<int> GetAuditLogsCountAsync(
        Guid? userId = null,
        string? action = null,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        var query = _dbSet.AsQueryable();

        if (userId.HasValue)
            query = query.Where(al => al.UserId == userId.Value);

        if (!string.IsNullOrEmpty(action))
            query = query.Where(al => al.Action.Contains(action));

        if (fromDate.HasValue)
            query = query.Where(al => al.CreatedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(al => al.CreatedAt <= toDate.Value);

        return await query.CountAsync();
    }

    public async Task<IEnumerable<AuditLog>> GetUserAuditLogsAsync(Guid userId, int limit = 10)
    {
        return await _dbSet
            .Include(al => al.User)
            .Where(al => al.UserId == userId)
            .OrderByDescending(al => al.CreatedAt)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<IEnumerable<AuditLog>> GetAuditLogsByActionAsync(string action, int limit = 100)
    {
        return await _dbSet
            .Include(al => al.User)
            .Where(al => al.Action == action)
            .OrderByDescending(al => al.CreatedAt)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<Dictionary<string, int>> GetActionStatisticsAsync(DateTime fromDate, DateTime toDate)
    {
        return await _dbSet
            .Where(al => al.CreatedAt >= fromDate && al.CreatedAt <= toDate)
            .GroupBy(al => al.Action)
            .ToDictionaryAsync(g => g.Key, g => g.Count());
    }

    public async Task<IEnumerable<AuditLog>> GetRecentCriticalActionsAsync(int hours = 24)
    {
        var cutoffDate = DateTime.UtcNow.AddHours(-hours);
        var criticalActions = new[] { "UserDeletion", "RoleChanged", "SystemSettingsChanged", "Impersonation" };

        return await _dbSet
            .Include(al => al.User)
            .Where(al => al.CreatedAt >= cutoffDate && criticalActions.Contains(al.Action))
            .OrderByDescending(al => al.CreatedAt)
            .ToListAsync();
    }
}