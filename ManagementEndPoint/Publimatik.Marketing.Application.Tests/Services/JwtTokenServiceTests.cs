using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Publimatik.Marketing.Application.Services.Auth;
using System.IdentityModel.Tokens.Jwt;
using Xunit;

namespace Publimatik.Marketing.Application.Tests.Services;

public class JwtTokenServiceTests
{
    private readonly JwtTokenService _service;

    public JwtTokenServiceTests()
    {
        var inMemory = new Dictionary<string, string?>
        {
            ["Jwt:SecretKey"] = "super_secret_dev_key_1234567890_super_secret_dev_key_1234567890",
            ["Jwt:Issuer"] = "TestIssuer",
            ["Jwt:Audience"] = "TestAudience",
            ["Jwt:ExpireHours"] = "1"
        }!;
        var config = new ConfigurationBuilder().AddInMemoryCollection(inMemory).Build();
    var store = new Fakes.FakeTokenRevocationStore();
    _service = new JwtTokenService(config, new NullLogger<JwtTokenService>(), store);
    }

    [Fact]
    public void GenerateToken_ShouldContainJti()
    {
    var token = _service.GenerateJwtToken(Guid.NewGuid(), "user@test.com", "User", "Role");
        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);
        jwt.Claims.Any(c => c.Type == JwtRegisteredClaimNames.Jti).Should().BeTrue();
    }

    [Fact]
    public async Task RevokeTokenAsync_ShouldInvalidateSubsequentValidation()
    {
    var token = _service.GenerateJwtToken(Guid.NewGuid(), "user2@test.com", "User2", "Role");
    (await _service.ValidateTokenAsync(token)).Should().BeTrue();
    await _service.RevokeTokenAsync(token);
    (await _service.ValidateTokenAsync(token)).Should().BeFalse();
    }

    [Fact]
    public async Task RevokeAllUserTokensAsync_ShouldInvalidateAllTokens()
    {
        var userId = Guid.NewGuid();
        var t1 = _service.GenerateJwtToken(userId, "u@test.com", "User", "Role");
        var t2 = _service.GenerateJwtToken(userId, "u@test.com", "User", "Role");
        (await _service.ValidateTokenAsync(t1)).Should().BeTrue();
        (await _service.ValidateTokenAsync(t2)).Should().BeTrue();

        await _service.RevokeAllUserTokensAsync(userId);

        (await _service.ValidateTokenAsync(t1)).Should().BeFalse();
        (await _service.ValidateTokenAsync(t2)).Should().BeFalse();
    }
}
