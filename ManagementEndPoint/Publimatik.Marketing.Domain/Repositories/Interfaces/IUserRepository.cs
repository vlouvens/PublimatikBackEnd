using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

public interface IUserRepository : IGenericRepository<User>
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetUserByEmailAsync(string email); // Alias pour cohérence avec AuthService
    Task<User?> GetByRefreshTokenAsync(string refreshToken);
    Task<User?> GetUserWithSubscriptionAsync(Guid userId);
}