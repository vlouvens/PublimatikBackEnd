using Publimatik.Marketing.Application.DTOs.Subscriptions;

namespace Publimatik.Marketing.Application.DTOs.Users
{
    /// <summary>
    /// DTO principal pour les informations utilisateur
    /// </summary>
    public record UserDto(
        Guid Id,
        string? Name,
        string? Email,
        string? Company,
        string Role,
        DateTime? CreatedAt,
        DateTime? UpdatedAt,
        DateTime? LastLoginAt = null,
        bool IsDeleted = false
    );

    /// <summary>
    /// DTO pour le profil utilisateur avec plus de details
    /// </summary>
    public record UserProfileDto(
        Guid Id,
        string Name,
        string Email,
        string? Company,
        string Role,
        DateTime CreatedAt,
        DateTime? UpdatedAt,
        DateTime? LastLoginAt,
        bool IsTwoFactorEnabled,
        string? ProfileImageUrl = null,
        Dictionary<string, object>? Preferences = null
    );

    /// <summary>
    /// DTO pour les statistiques utilisateur
    /// </summary>
    public record UserStatsDto(
        int TotalPosts,
        int PublishedPosts,
        int DraftPosts,
        DateTime? LastLoginAt,
        DateTime MemberSince,
        int TotalConnections = 0,
        Dictionary<string, int>? ActivityByMonth = null
    );

    /// <summary>
    /// DTO pour creer un utilisateur
    /// </summary>
    public record CreateUserRequest(
        string Name,
        string Email,
        string Password,
        string? Company = null,
        string Role = "User"
    );

    /// <summary>
    /// DTO pour mettre e jour un utilisateur
    /// </summary>
    public record UpdateUserRequest(
        string? Name = null,
        string? Company = null
    );

    /// <summary>
    /// DTO pour changer le mot de passe
    /// </summary>
    public record ChangePasswordRequest(
        string CurrentPassword,
        string NewPassword
    );

    /// <summary>
    /// DTO de reponse pour les operations utilisateur
    /// </summary>
    public record UserOperationResponse(
        bool Success,
        string? Message = null,
        UserDto? User = null,
        List<string>? Errors = null
    );

     public class RoleDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public bool IsSystem { get; set; }
        public int Priority { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public IEnumerable<PermissionDto> Permissions { get; set; } = new List<PermissionDto>();
    }

    public class PermissionDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Module { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public bool IsSystem { get; set; }
    }

    public class CreateRoleDto
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int Priority { get; set; } = 100;
        public IEnumerable<Guid> PermissionIds { get; set; } = new List<Guid>();
    }

    public class UpdateRoleDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
        public int Priority { get; set; } = 100;
        public IEnumerable<Guid> PermissionIds { get; set; } = new List<Guid>();
    }
}