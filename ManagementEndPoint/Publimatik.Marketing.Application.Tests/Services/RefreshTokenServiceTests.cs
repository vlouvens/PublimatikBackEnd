using System.Security.Cryptography;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Publimatik.Marketing.Application.Services.Auth;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Xunit;

namespace Publimatik.Marketing.Application.Tests.Services;

public class RefreshTokenServiceTests
{
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly RefreshTokenService _service;

    public RefreshTokenServiceTests()
    {
        _service = new RefreshTokenService(_userRepo.Object, new NullLogger<RefreshTokenService>());
    }

    [Fact]
    public void GenerateRefreshToken_ShouldReturnBase64String_OfSufficientLength()
    {
        var token = _service.GenerateRefreshToken();
        token.Should().NotBeNullOrWhiteSpace();
        // 64 random bytes -> base64 length ~ 88 chars
        token.Length.Should().BeGreaterOrEqualTo(80);
        // Valid base64
        Action act = () => Convert.FromBase64String(token);
        act.Should().NotThrow();
    }

    [Fact]
    public async Task ValidateRefreshTokenAsync_ShouldReturnFalse_WhenTokenMismatch()
    {
        var userId = Guid.NewGuid();
        var storedPlain = _service.GenerateRefreshToken();
        var different = _service.GenerateRefreshToken();

        var user = new User
        {
            Id = userId,
            RefreshToken = Convert.ToBase64String(SHA256.Create().ComputeHash(System.Text.Encoding.UTF8.GetBytes(storedPlain))),
            RefreshTokenExpiryTime = DateTime.UtcNow.AddMinutes(10)
        };
        _userRepo.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync(user);

        var ok = await _service.ValidateRefreshTokenAsync(userId, different);
        ok.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateRefreshTokenAsync_ShouldReturnTrue_ForCorrectToken()
    {
        var userId = Guid.NewGuid();
        var plain = _service.GenerateRefreshToken();
        var user = new User
        {
            Id = userId,
            RefreshToken = Convert.ToBase64String(SHA256.Create().ComputeHash(System.Text.Encoding.UTF8.GetBytes(plain))),
            RefreshTokenExpiryTime = DateTime.UtcNow.AddMinutes(10)
        };
        _userRepo.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync(user);

        var ok = await _service.ValidateRefreshTokenAsync(userId, plain);
        ok.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateRefreshTokenAsync_ShouldFail_ForOldToken_AfterRotation()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var original = _service.GenerateRefreshToken();
        var user = new User
        {
            Id = userId,
            RefreshToken = Convert.ToBase64String(SHA256.Create().ComputeHash(System.Text.Encoding.UTF8.GetBytes(original))),
            RefreshTokenExpiryTime = DateTime.UtcNow.AddMinutes(10)
        };
        _userRepo.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync(user);

        // Act (rotation)
        var newToken = _service.GenerateRefreshToken();
        await _service.UpdateUserRefreshTokenAsync(userId, newToken, DateTime.UtcNow.AddMinutes(10));

        // Assert: ancien échoue
        (await _service.ValidateRefreshTokenAsync(userId, original)).Should().BeFalse();
        // Assert: nouveau fonctionne
        (await _service.ValidateRefreshTokenAsync(userId, newToken)).Should().BeTrue();
    }
}
