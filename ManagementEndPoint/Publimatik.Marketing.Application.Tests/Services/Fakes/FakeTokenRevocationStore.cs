using Publimatik.Marketing.Domain.Interfaces.Security;

namespace Publimatik.Marketing.Application.Tests.Services.Fakes;

public class FakeTokenRevocationStore : ITokenRevocationStore
{
    private readonly HashSet<string> _tokens = new();
    private readonly HashSet<string> _jtis = new();
    private readonly Dictionary<Guid, HashSet<string>> _user = new();

    public Task AddRevokedTokenAsync(string token, string? jti, Guid? userId, DateTime? expiresAtUtc)
    {
        _tokens.Add(token);
        if (!string.IsNullOrEmpty(jti)) _jtis.Add(jti);
        if (userId.HasValue)
        {
            if (!_user.TryGetValue(userId.Value, out var set)) { set = new HashSet<string>(); _user[userId.Value] = set; }
            set.Add(token);
        }
        return Task.CompletedTask;
    }

    public Task<bool> IsTokenRevokedAsync(string token) => Task.FromResult(_tokens.Contains(token));
    public Task<bool> IsJtiRevokedAsync(string jti) => Task.FromResult(_jtis.Contains(jti));
    public Task RevokeAllUserTokensAsync(Guid userId)
    {
        if (_user.TryGetValue(userId, out var set))
        {
            foreach (var t in set) _tokens.Add(t);
        }
        return Task.CompletedTask;
    }
}
