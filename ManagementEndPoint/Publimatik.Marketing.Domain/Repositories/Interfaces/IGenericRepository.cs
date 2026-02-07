using Microsoft.EntityFrameworkCore.Storage;
using System.Linq.Expressions;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

public interface IGenericRepository<T> where T : class
{
    Task<T?> GetByIdAsync(Guid id);
    Task<IEnumerable<T>> GetAllAsync();
    Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate);
    Task<T> AddAsync(T entity);
    Task<T> UpdateAsync(T entity);
    Task<bool> DeleteAsync(Guid id);
    Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate);
    Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null);
    Task<IEnumerable<T>> AddRangeAsync(IEnumerable<T> entities);
    Task<IEnumerable<T>> UpdateRangeAsync(IEnumerable<T> entities);
    Task<int> DeleteRangeAsync(Expression<Func<T, bool>> predicate);
    Task<(IEnumerable<T> Items, int TotalCount)> GetPagedAsync(int pageIndex, int pageSize, Expression<Func<T, bool>>? predicate = null, Expression<Func<T, object>>? orderBy = null, bool ascending = true);
    Task BulkInsertAsync(IEnumerable<T> entities);
    Task BulkUpdateAsync(IEnumerable<T> entities);
    Task BulkDeleteAsync(Expression<Func<T, bool>> predicate);
    Task ExecuteInTransactionAsync(Func<Task> action);
    Task SaveChangesAsync();
    IQueryable<T> Query();
    Task<Guid> AddAndReturnIdAsync(T entity);
    Task<Guid> AddAndReturnIdAsync(IEnumerable<T> entities);   
    Task<Guid> AddAndReturnIdAsync(T entity, Func<T, Guid> idSelector);
    Task<Guid> AddAndReturnIdAsync(IEnumerable<T> entities, Func<T, Guid> idSelector);
    Task<Guid> AddAndReturnIdAsync(T entity, Func<T, Task<Guid>> idSelector);
    Task<Guid> AddAndReturnIdAsync(IEnumerable<T> entities, Func<T, Task<Guid>> idSelector);
    Task<Guid> AddAndReturnIdAsync(T entity, Func<T, CancellationToken, Task<Guid>> idSelector, CancellationToken cancellationToken = default);
    Task<Guid> AddAndReturnIdAsync(IEnumerable<T> entities, Func<T, CancellationToken, Task<Guid>> idSelector, CancellationToken cancellationToken = default);
    Task<Guid> AddAndReturnIdAsync(T entity, Func<T, Guid> idSelector, CancellationToken cancellationToken);
    Task<IDbContextTransaction> BeginTransactionAsync();

}