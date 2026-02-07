using Publimatik.Marketing.Application.DTOs.Auth;

namespace Publimatik.Marketing.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<bool> ValidateTokenAsync(string token);
    Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request);
    Task<bool> RevokeTokenAsync(string refreshToken);
    Task<bool> RevokeTokenAsync(string token, string? jwtIdentifier);
    Task RevokeAllUserTokensAsync(Guid userId);
    Task SendVerificationEmailAsync(SendVerificationEmailRequest sendVerificationEmailRequest);
    Task<bool> VerifyEmailAsync(VerifyEmailRequest request);
    Task ForgotPasswordAsync(ForgotPasswordRequest forgotPasswordRequest);
    Task<bool> ResetPasswordAsync(ResetPasswordRequest resetPasswordRequest);
    Task<UserProfileResponse> GetUserProfileAsync(Guid userId);
    Task<List<UserSessionResponse>> GetActiveSessionsAsync(Guid userId);
    Task<bool> RevokeSessionAsync(Guid userId, string sessionId);
}