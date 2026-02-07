using System;
using System.Collections.Generic;

namespace Publimatik.GestionMarketing.Api.Models
{
    /// <summary>
    /// Résultat de publication d'un post
    /// </summary>
    public class PostPublishingResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public Guid PostId { get; set; }
        public DateTime PublishedAt { get; set; }
        public List<PlatformPublishResult> PlatformResults { get; set; } = new List<PlatformPublishResult>();
        public Dictionary<string, object>? Analytics { get; set; }
        public string? ErrorCode { get; set; }
        public List<string> Warnings { get; set; } = new List<string>();
    }

    /// <summary>
    /// Résultat de programmation d'un post
    /// </summary>
    public class PostSchedulingResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public Guid PostId { get; set; }
        public DateTime ScheduledFor { get; set; }
        public string? JobId { get; set; }
        public List<string> Platforms { get; set; } = new List<string>();
        public string? ErrorCode { get; set; }
        public List<string> Warnings { get; set; } = new List<string>();
    }

    /// <summary>
    /// Résultat d'actions en lot sécurisées
    /// </summary>
    public class SecureBulkActionResult
    {
        public bool Success { get; set; }
        public string RequestedAction { get; set; } = string.Empty;
        public int TotalRequested { get; set; }
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
        public Dictionary<Guid, string> Results { get; set; } = new Dictionary<Guid, string>();
        public List<string> Errors { get; set; } = new List<string>();
        public string? BatchId { get; set; }
        public TimeSpan ProcessingTime { get; set; }
    }

    /// <summary>
    /// Résultat de publication sur une plateforme spécifique
    /// </summary>
    public class PlatformPublishResult
    {
        public string Platform { get; set; } = string.Empty;
        public bool Success { get; set; }
        public string? ExternalId { get; set; }
        public string? Message { get; set; }
        public string? ErrorCode { get; set; }
        public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
        public Dictionary<string, object>? PlatformData { get; set; }
    }

    /// <summary>
    /// Résultat de duplication de post
    /// </summary>
    public class PostDuplicationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public Guid? OriginalPostId { get; set; }
        public Guid? DuplicatedPostId { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? ErrorCode { get; set; }
        public List<string> Warnings { get; set; } = new List<string>();
    }

    /// <summary>
    /// Résultat d'archivage de post
    /// </summary>
    public class PostArchiveResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public Guid PostId { get; set; }
        public DateTime ArchivedAt { get; set; }
        public string? ArchiveLocation { get; set; }
        public string? ErrorCode { get; set; }
    }

    /// <summary>
    /// Résultat de suppression de post
    /// </summary>
    public class PostDeleteResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public Guid PostId { get; set; }
        public DateTime DeletedAt { get; set; }
        public bool PermanentDelete { get; set; }
        public string? ErrorCode { get; set; }
        public List<string> CleanupActions { get; set; } = new List<string>();
    }

    /// <summary>
    /// Résultat générique d'opération sur post
    /// </summary>
    public class PostOperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public Guid PostId { get; set; }
        public string Operation { get; set; } = string.Empty;
        public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
        public string? ErrorCode { get; set; }
        public Dictionary<string, object>? Data { get; set; }
    }
}
