namespace Publimatik.Marketing.Domain.Entities;

public class User 
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Company { get; set; } // Ajout de la propriete Company
    public string PasswordHash { get; set; } = string.Empty;
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiryTime { get; set; }    
    // Nouvelles propriétés de sécurité / conformité
    public bool IsEmailVerified { get; set; }
    public DateTime? EmailVerifiedAt { get; set; }
    public string? EmailVerificationToken { get; set; }
    public DateTime? EmailVerificationTokenExpiresAt { get; set; }
    public bool MustChangePassword { get; set; }
    public DateTime? LastPasswordChangeAt { get; set; }
    public string? PasswordResetToken { get; set; }
    public DateTime? PasswordResetTokenExpiresAt { get; set; }
    public string? SecurityStamp { get; set; }
    public int SecurityLevel { get; set; } = 0; // 0=normal,1=privileged,2=admin elevé
    public string? AllowedIpRanges { get; set; } // JSON array
    public bool IsLocked { get; set; }
    public DateTime? LockedAt { get; set; }
    public string? LockReason { get; set; }
    //public Guid? CreatedByUserId { get; set; }
    //public Guid? UpdatedByUserId { get; set; }
    public Guid? CompanyId { get; set; }
    // Proprietes pour Stripe
    public string? StripeCustomerId { get; set; }
    
    // Proprietes pour noms separes (utilisees par le SubscriptionService)
    public string FirstName 
    { 
        get 
        {
            var local = Name ?? string.Empty;
            var parts = local.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length > 0 ? parts[0] : local;
        }
    }
    
    public string LastName 
    { 
        get 
        {
            var local = Name ?? string.Empty;
            var parts = local.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length > 1 ? string.Join(" ", parts.Skip(1)) : string.Empty;
        }
    }
    
    // New properties for SuperAdmin functionality
    public string Role { get; set; } = "User"; // User, Admin, SuperAdmin
    public bool IsDeleted { get; set; } = false; // Soft delete
    public DateTime? DeletedAt { get; set; }
    public bool IsTwoFactorEnabled { get; set; } = false;
    public string? TwoFactorSecretKey { get; set; }
    public string? LastLoginIp { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public int FailedLoginAttempts { get; set; } = 0;
    public DateTime? LockedUntil { get; set; }
    
    // Navigation properties
    public Subscription? Subscription { get; set; }
    public ICollection<Post> Posts { get; set; } = new List<Post>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
    public ICollection<SocialMediaAccount> SocialMediaAccounts { get; set; } = new List<SocialMediaAccount>();
    public ICollection<MediaUpload> MediaUploads { get; set; } = new List<MediaUpload>();
    public ICollection<FeatureUsage> FeatureUsages { get; set; } = new List<FeatureUsage>();
    public ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
    public ICollection<UserSetting> Settings { get; set; } = new List<UserSetting>();
    public ICollection<Article> Articles { get; set; } = new List<Article>();
    public ICollection<UserConfirmationToken> ConfirmationTokens { get; set; } = new List<UserConfirmationToken>();
    public ICollection<UserAuditEntry> AuditEntries { get; set; } = new List<UserAuditEntry>();
    public ICollection<Trial> Trials { get; set; } = new List<Trial>(); // Ajout de la navigation property pour les essais

    public string? UserName { get; set; }
    public string? ProfilePictureUrl { get; set; } // URL de la photo de profil
    public string? Language { get; set; } // Langue préférée de l'utilisateur
    public string? TimeZone { get; set; } // Fuseau horaire de l'utilisateur
    public string? PhoneNumber { get; set; } // Numéro de téléphone de l'utilisateur
    public string? Address { get; set; } // Adresse de l'utilisateur
    public string? City { get; set; } // Ville de l'utilisateur
    public string? Country { get; set; } // Pays de l'utilisateur
    public string? PostalCode { get; set; } // Code postal de l'utilisateur
    public string? Bio { get; set; } // Biographie de l'utilisateur
    public string? WebsiteUrl { get; set; } // URL du site web de l'utilisateur
    public string? SocialMediaLinks { get; set; } // Liens vers les réseaux sociaux de l'utilisateur
    public string? PreferencesJson { get; set; } // Préférences diverses (JSON)
}