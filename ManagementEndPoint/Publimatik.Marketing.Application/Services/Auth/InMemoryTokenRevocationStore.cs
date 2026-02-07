using System.Collections.Concurrent;
using Publimatik.Marketing.Domain.Interfaces.Security; // ✅ Utiliser Domain au lieu d'Application

namespace Publimatik.Marketing.Application.Services.Auth;

/// <summary>
/// Implémentation en mémoire simple. Thread-safe. Nettoyage basique.
/// </summary>
public class InMemoryTokenRevocationStore : ITokenRevocationStore
{
    private class Entry { public string Token { get; set; } = string.Empty; public string? Jti { get; set; } public Guid? UserId { get; set; } public DateTime? ExpiresAtUtc { get; set; } }
    private readonly ConcurrentDictionary<string, Entry> _tokens = new(); // token -> entry
    private readonly ConcurrentDictionary<string, byte> _jtis = new();      // jti -> marker
    private readonly ConcurrentDictionary<Guid, HashSet<string>> _userTokens = new();

    public Task AddRevokedTokenAsync(string token, string? jti, Guid? userId, DateTime? expiresAtUtc)
    {
        var entry = new Entry { Token = token, Jti = jti, UserId = userId, ExpiresAtUtc = expiresAtUtc };
        _tokens[token] = entry;
        if (!string.IsNullOrEmpty(jti)) _jtis[jti] = 1;
        if (userId.HasValue)
        {
            var set = _userTokens.GetOrAdd(userId.Value, _ => new HashSet<string>());
            lock (set) set.Add(token);
        }
        Cleanup();
        return Task.CompletedTask;
    }

    public Task<bool> IsTokenRevokedAsync(string token) => Task.FromResult(_tokens.ContainsKey(token));
    public Task<bool> IsJtiRevokedAsync(string jti) => Task.FromResult(_jtis.ContainsKey(jti));

    public Task RevokeAllUserTokensAsync(Guid userId)
    {
        if (_userTokens.TryGetValue(userId, out var set))
        {
            lock (set)
            {
                foreach (var t in set)
                {
                    if (_tokens.TryGetValue(t, out var e) && !string.IsNullOrEmpty(e.Jti))
                        _jtis[e.Jti] = 1;
                }
            }
        }
        return Task.CompletedTask;
    }

    private void Cleanup()
    {
        if (_tokens.Count < 2000) return;
        var threshold = DateTime.UtcNow.AddHours(-2);
        foreach (var kv in _tokens.ToArray())
        {
            if (kv.Value.ExpiresAtUtc.HasValue && kv.Value.ExpiresAtUtc < threshold)
            {
                _tokens.TryRemove(kv.Key, out _);
            }
        }
    }
}
