using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

public interface IAuditLogRepository : IGenericRepository<AuditLog>
{
    Task<IEnumerable<AuditLog>> GetAuditLogsAsync(
        int page,
        int pageSize,
        Guid? userId = null,
        string? action = null,
        DateTime? fromDate = null,
        DateTime? toDate = null);

    Task<int> GetAuditLogsCountAsync(
        Guid? userId = null,
        string? action = null,
        DateTime? fromDate = null,
        DateTime? toDate = null);
    Task<IEnumerable<AuditLog>> GetPagedAsync(int page, int pageSize);
    Task<IEnumerable<AuditLog>> GetUserAuditLogsAsync(Guid userId, int limit = 10);
    Task SaveChangesAsync();

}