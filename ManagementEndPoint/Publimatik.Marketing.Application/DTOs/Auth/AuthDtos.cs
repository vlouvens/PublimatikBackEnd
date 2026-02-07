using System.ComponentModel.DataAnnotations;

namespace Publimatik.Marketing.Application.DTOs.Auth;

public record RegisterRequest(
    string Name,
    string Email,
    string Password,
    string? UserAgent,
    string? IpAddress,
    string? Company = null,
    string? Language = null
    );

public record LoginRequest(
    string Email,
    string Password,
    string? UserAgent,
    string? IpAddress
);

public record RefreshTokenRequest(
    string RefreshToken,
    string? Token,
    string? UserAgent,
    string? IpAddress
);

// DTO pour la réponse utilisateur après authentification
public record AuthUserDto(
    Guid Id,
    string Name,
    string Email,
    string Role,
    DateTime CreatedAt,
    string? Company,
    DateTime? RefreshTokenExpiresAt,
    DateTime? UpdatedAt = null,
    DateTime? LastLoginAt = null);

// Réponse d'authentification
public record AuthResponse(
    bool Success,
    string? Token = null,
    string? RefreshToken = null,
    string? Message = null,
    AuthUserDto? User = null)
{
    // Constructeur pour les erreurs
    public AuthResponse(bool success, string message) : this(success, null, null, message, null) { }

    // Constructeur pour les succès avec token
    public AuthResponse(bool success, string token, AuthUserDto user, string? message = null)
        : this(success, token, null, message, user) { }
}

public record SendVerificationEmailRequest([Required, EmailAddress] string Email, string? clientIp);
public record VerifyEmailRequest([Required] string Token);
public record ForgotPasswordRequest([Required, EmailAddress] string Email, string? clientIp);
public record ResetPasswordRequest([Required] string Token, [Required] string NewPassword, string? clientIp);

public record UserProfileResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public bool IsEmailVerified { get; init; }
    public bool IsTwoFactorEnabled { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? LastLoginAt { get; init; }
}

public record UserSessionResponse
{
    public string SessionId { get; init; } = string.Empty;
    public string DeviceInfo { get; init; } = string.Empty;
    public string IpAddress { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime LastActivityAt { get; init; }
    public bool IsCurrentSession { get; init; }
}

public class SecurityException : Exception
{
    public SecurityException(string message) : base(message) { }
    public SecurityException(string message, Exception innerException) : base(message, innerException) { }
}