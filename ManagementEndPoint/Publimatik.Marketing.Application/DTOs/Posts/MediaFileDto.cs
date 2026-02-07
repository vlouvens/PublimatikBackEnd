namespace Publimatik.Marketing.Application.DTOs.Posts
{
    /// <summary>
    /// DTO pour les fichiers média associés aux posts
    /// </summary>
    public class MediaFileDto
    {
        /// <summary>
        /// Identifiant unique du fichier média
        /// </summary>
        public Guid Id { get; set; }

        public Guid PostId { get; set; }

        /// <summary>
        /// Nom du fichier original
        /// </summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// URL d'accès au fichier
        /// </summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Type de fichier (image/jpeg, video/mp4, etc.)
        /// </summary>
        public string FileType { get; set; } = string.Empty;

        /// <summary>
        /// Type de média (image, video, etc.) - Propriété alias pour compatibilité
        /// </summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>
        /// Type MIME du fichier
        /// </summary>
        public string? MimeType { get; set; }

        /// <summary>
        /// Taille du fichier en octets
        /// </summary>
        public long FileSize { get; set; }

        /// <summary>
        /// Date de création du fichier
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Miniature pour les images (optionnel)
        /// </summary>
        public string? ThumbnailUrl { get; set; }

        /// <summary>
        /// Description alternative pour l'accessibilité
        /// </summary>
        public string? AltText { get; set; }

        /// <summary>
        /// Largeur de l'image ou de la vidéo (en pixels)
        /// </summary>
        public int? Width { get; set; }

        /// <summary>
        /// Hauteur de l'image ou de la vidéo (en pixels)
        /// </summary>
        public int? Height { get; set; }

        /// <summary>
        /// Durée de la vidéo ou de l'audio
        /// </summary>
        public int? Duration { get; set; }

        /// <summary>
        /// Ordre d'affichage du fichier
        /// </summary>
        public int Order { get; set; }

        /// <summary>
        /// Indique si le fichier a été traité
        /// </summary>
        public bool IsProcessed { get; set; }
    }
}
