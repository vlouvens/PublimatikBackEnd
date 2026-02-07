using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.Interfaces.Audit;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;

namespace Publimatik.Marketing.Application.Services.Audit;

/// <summary>
/// Service d'audit pour enregistrer les actions des utilisateurs
/// </summary>
public class AuditService : IAuditService
{
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly ILogger<AuditService> _logger;

    public AuditService(
        IAuditLogRepository auditLogRepository,
        ILogger<AuditService> logger)
    {
        _auditLogRepository = auditLogRepository;
        _logger = logger;
    }

    public async Task LogUserCreatedAsync(Guid userId, string email, string? ipAddress, string? userAgent)
    {
        await LogActionInternalAsync(
            action: "USER_CREATED",
            userId: userId,
            details: $"Nouveau compte créé pour {email}",
            ipAddress: ipAddress,
            userAgent: userAgent
        );
    }

    public async Task LogUserLoginAsync(Guid userId, string email, string? ipAddress, string? userAgent, bool success)
    {
        var action = success ? "USER_LOGIN_SUCCESS" : "USER_LOGIN_FAILURE";
        var details = success 
            ? $"Connexion réussie pour {email}" 
            : $"Échec de connexion pour {email}";

        await LogActionInternalAsync(
            action: action,
            userId: userId,
            details: details,
            ipAddress: ipAddress,
            userAgent: userAgent
        );
    }

    public async Task LogUserLogoutAsync(Guid userId, string email, string? ipAddress, string? userAgent)
    {
        await LogActionInternalAsync(
            action: "USER_LOGOUT",
            userId: userId,
            details: $"Déconnexion de {email}",
            ipAddress: ipAddress,
            userAgent: userAgent
        );
    }

    public async Task LogLoginFailureAsync(string email, string? ipAddress, string? userAgent, string reason)
    {
        await LogActionInternalAsync(
            action: "LOGIN_FAILURE",
            userId: null,
            details: $"Échec de connexion pour {email}: {reason}",
            ipAddress: ipAddress,
            userAgent: userAgent
        );
    }

    public async Task LogPasswordResetAsync(Guid userId, string email, string? ipAddress, string? userAgent)
    {
        await LogActionInternalAsync(
            action: "PASSWORD_RESET",
            userId: userId,
            details: $"Réinitialisation de mot de passe pour {email}",
            ipAddress: ipAddress,
            userAgent: userAgent
        );
    }

    public async Task LogEmailVerifiedAsync(Guid userId, string email, string? ipAddress, string? userAgent)
    {
        await LogActionInternalAsync(
            action: "EMAIL_VERIFIED",
            userId: userId,
            details: $"Email vérifié pour {email}",
            ipAddress: ipAddress,
            userAgent: userAgent
        );
    }

    public async Task LogActionAsync(string action, Guid? userId, string? details, string? ipAddress, string? userAgent)
    {
        await LogActionInternalAsync(action, userId, details, ipAddress, userAgent);
    }

    private async Task LogActionInternalAsync(string action, Guid? userId, string? details, string? ipAddress, string? userAgent)
    {
        try
        {
            var auditLog = new AuditLog
            {
                Id = Guid.NewGuid(),
                Action = action,
                UserId = userId ?? Guid.Empty,
                Details = details ?? string.Empty,
                IpAddress = ipAddress ?? "unknown",
                UserAgent = userAgent ?? "unknown",
                Timestamp = DateTime.UtcNow
            };

            await _auditLogRepository.AddAsync(auditLog);
            
            _logger.LogInformation(
                "Audit log created: Action={Action}, UserId={UserId}, IP={IpAddress}",
                action, userId, ipAddress);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Failed to create audit log: Action={Action}, UserId={UserId}, IP={IpAddress}",
                action, userId, ipAddress);
            // Ne pas faire échouer l'opération principale si l'audit échoue
        }
    }
}
