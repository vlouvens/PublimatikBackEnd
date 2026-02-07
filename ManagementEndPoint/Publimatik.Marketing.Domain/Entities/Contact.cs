namespace Publimatik.Marketing.Domain.Entities;

// Table principale pour les demandes de contact
public class ContactRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    // Informations de contact (champs du formulaire)
    public string FullName { get; set; } = string.Empty; // "Nom complet"
    public string Email { get; set; } = string.Empty; // "Email"
    public string? Company { get; set; } // "Entreprise" (optionnel)
    public string Subject { get; set; } = string.Empty; // "Sujet"
    public string Message { get; set; } = string.Empty; // "Message"
    
    // Informations additionnelles
    public string? Phone { get; set; }
    public string? UserAgent { get; set; }
    public string? IpAddress { get; set; }
    public string? RefererUrl { get; set; }
    
    // Gestion du statut
    public string Status { get; set; } = "new"; // new, in_progress, resolved, archived
    public string Priority { get; set; } = "normal"; // low, normal, high, urgent
    public string? Category { get; set; } // support, sales, partnership, bug, feature_request
    
    // Suivi et assignation
    public Guid? AssignedToUserId { get; set; }
    public DateTime? FirstResponseAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public int ResponseCount { get; set; } = 0;
    
    // Informations syst�me
    public string Source { get; set; } = "website"; // website, mobile_app, api
    public bool IsSpam { get; set; } = false;
    public decimal? SpamScore { get; set; } // Score spam 0.00-1.00
    public bool IsArchived { get; set; } = false;
    
    // Timestamps
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User? AssignedTo { get; set; }
    public ICollection<ContactResponse> Responses { get; set; } = new List<ContactResponse>();
    public ICollection<ContactNotification> Notifications { get; set; } = new List<ContactNotification>();
}

// Table pour les r�ponses administratUS
public class ContactResponse
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ContactRequestId { get; set; }
    
    // R�ponse
    public Guid ResponderId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string MessageType { get; set; } = "response"; // response, note, escalation
    
    // Statut de la communication
    public bool IsPublic { get; set; } = true; // Visible par le demandUS
    public bool IsSent { get; set; } = false;
    public DateTime? SentAt { get; set; }
    public string? EmailMessageId { get; set; }
    
    // M�tadonn�es
    public int? ResponseTime { get; set; } // Temps de r�ponse en minutes
    public string? Attachments { get; set; } // JSON - Pi�ces jointes �ventuelles
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ContactRequest ContactRequest { get; set; } = null!;
    public User Responder { get; set; } = null!;
}

// Table des notifications admin pour nouveaux contacts
public class ContactNotification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ContactRequestId { get; set; }
    
    // Notification
    public string NotificationType { get; set; } = string.Empty; // new_contact, urgent_contact, follow_up_due
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public Guid? RecipientUserId { get; set; } // Admin destinataire (NULL = tous)
    
    // Statut notification
    public bool IsRead { get; set; } = false;
    public DateTime? ReadAt { get; set; }
    public Guid? ReadBy { get; set; }
    
    // Configuration d'envoi
    public bool SendEmail { get; set; } = true;
    public bool EmailSent { get; set; } = false;
    public bool SendDashboard { get; set; } = true;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ContactRequest ContactRequest { get; set; } = null!;
    public User? RecipientUser { get; set; }
    public User? ReadByUser { get; set; }
}

// Configuration des notifications de contact
public class ContactSetting
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Category { get; set; } = "general"; // general, email, dashboard, spam
    public bool IsActive { get; set; } = true;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public Guid? UpdatedBy { get; set; }

    // Navigation property
    public User? UpdatedByUser { get; set; }
}

// Templates d'emails pour les r�ponses automatiques
public class ContactEmailTemplate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty; // auto_reply, first_response, resolution, etc.
    public string Name { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty; // Peut contenir des variables {{nom}}, {{sujet}}
    public string BodyHtml { get; set; } = string.Empty; // Template HTML avec variables
    public string BodyText { get; set; } = string.Empty; // Version texte
    public bool IsActive { get; set; } = true;
    public bool IsDefault { get; set; } = false;
    public string? Category { get; set; } // support, sales, general
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}