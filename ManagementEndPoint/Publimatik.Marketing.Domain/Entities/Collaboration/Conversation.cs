namespace Publimatik.Marketing.Domain.Entities.Collaboration;

public class Conversation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Type { get; set; } = "direct"; // direct, group, system
    public bool IsArchived { get; set; }
    public DateTime? LastMessageAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ConversationParticipant> Participants { get; set; } = new List<ConversationParticipant>();
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}

public class ConversationParticipant
{
    public Guid ConversationId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = "member"; // member, admin
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LeftAt { get; set; }

    public Conversation Conversation { get; set; } = null!;
    public User User { get; set; } = null!;
}

public class Message
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ConversationId { get; set; }
    public Guid SenderId { get; set; }
    public Guid? ParentMessageId { get; set; }
    public string Type { get; set; } = "text"; // text, system, attachment
    public string? Content { get; set; }
    public string? Metadata { get; set; } // JSON
    public bool IsEdited { get; set; }
    public DateTime? EditedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Conversation Conversation { get; set; } = null!;
    public User Sender { get; set; } = null!;
    public Message? ParentMessage { get; set; }
    public ICollection<MessageTranslation> Translations { get; set; } = new List<MessageTranslation>();
}

public class MessageTranslation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MessageId { get; set; }
    public string Locale { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;

    public Message Message { get; set; } = null!;
    public SupportedLanguage Language { get; set; } = null!;
}
