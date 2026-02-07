using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces;

/// <summary>
/// Interface repository pour la gestion de la queue de publication
/// Gère les jobs de publication en arrière-plan avec support retry et monitoring
/// </summary>
public interface IPublishingJobQueueRepository : IGenericRepository<PublishingJobQueue>
{
    /// <summary>
    /// Récupère les jobs en attente de traitement (status = "Queued" et ScheduledFor <= now)
    /// </summary>
    /// <returns>Liste des jobs prêts à être traités</returns>
    Task<IEnumerable<PublishingJobQueue>> GetPendingJobsAsync();
    
    /// <summary>
    /// Récupère les jobs échoués éligibles pour un retry
    /// </summary>
    /// <returns>Jobs avec status = "Failed" et RetryCount < MaxRetryAttempts</returns>
    Task<IEnumerable<PublishingJobQueue>> GetJobsForRetryAsync();
    
    /// <summary>
    /// Récupère tous les jobs pour un post donné
    /// </summary>
    /// <param name="postId">ID du post</param>
    /// <returns>Liste des jobs pour ce post</returns>
    Task<IEnumerable<PublishingJobQueue>> GetJobsByPostIdAsync(Guid postId);
    
    /// <summary>
    /// Récupère les jobs pour un utilisateur donné avec filtres
    /// </summary>
    /// <param name="userId">ID de l'utilisateur</param>
    /// <param name="status">Filtre par status (optionnel)</param>
    /// <param name="platform">Filtre par plateforme (optionnel)</param>
    /// <param name="skip">Nombre d'éléments à ignorer</param>
    /// <param name="take">Nombre d'éléments à récupérer</param>
    /// <returns>Jobs paginés pour l'utilisateur</returns>
    Task<IEnumerable<PublishingJobQueue>> GetJobsByUserIdAsync(Guid userId, string? status = null, 
        string? platform = null, int skip = 0, int take = 50);
    
    /// <summary>
    /// Met à jour le status d'un job avec gestion des timestamps
    /// </summary>
    /// <param name="jobId">ID du job</param>
    /// <param name="status">Nouveau status</param>
    /// <param name="errorMessage">Message d'erreur (optionnel)</param>
    /// <returns>True si la mise à jour a réussi</returns>
    Task<bool> UpdateJobStatusAsync(Guid jobId, string status, string? errorMessage = null);
    
    /// <summary>
    /// Met à jour le nombre de retry et planifie le prochain essai
    /// </summary>
    /// <param name="jobId">ID du job</param>
    /// <param name="nextRetryAt">Date du prochain retry</param>
    /// <param name="errorMessage">Message d'erreur</param>
    /// <returns>True si la mise à jour a réussi</returns>
    Task<bool> ScheduleRetryAsync(Guid jobId, DateTime nextRetryAt, string? errorMessage = null);
    
    /// <summary>
    /// Marque un job comme terminé avec succès
    /// </summary>
    /// <param name="jobId">ID du job</param>
    /// <param name="externalId">ID externe retourné par la plateforme (optionnel)</param>
    /// <returns>True si la mise à jour a réussi</returns>
    Task<bool> MarkJobAsCompletedAsync(Guid jobId, string? externalId = null);
    
    /// <summary>
    /// Compte le nombre de jobs en queue
    /// </summary>
    /// <returns>Nombre de jobs avec status "Queued"</returns>
    Task<int> GetQueuedJobsCountAsync();
    
    /// <summary>
    /// Compte le nombre de jobs en cours de traitement
    /// </summary>
    /// <returns>Nombre de jobs avec status "Processing"</returns>
    Task<int> GetProcessingJobsCountAsync();
    
    /// <summary>
    /// Récupère les statistiques de publication pour une période donnée
    /// </summary>
    /// <param name="fromDate">Date de début</param>
    /// <param name="toDate">Date de fin</param>
    /// <param name="userId">ID utilisateur (optionnel)</param>
    /// <returns>Statistiques de publication</returns>
    Task<PublishingStatistics> GetPublishingStatisticsAsync(DateTime fromDate, DateTime toDate, Guid? userId = null);
    
    /// <summary>
    /// Récupère les jobs par status avec pagination
    /// </summary>
    /// <param name="status">Status à filtrer</param>
    /// <param name="skip">Nombre d'éléments à ignorer</param>
    /// <param name="take">Nombre d'éléments à récupérer</param>
    /// <returns>Jobs paginés par status</returns>
    Task<IEnumerable<PublishingJobQueue>> GetJobsByStatusAsync(string status, int skip = 0, int take = 50);
    
    /// <summary>
    /// Supprime les anciens jobs terminés pour éviter l'accumulation
    /// </summary>
    /// <param name="olderThan">Date limite - jobs plus anciens seront supprimés</param>
    /// <param name="cancellationToken">Token d'annulation</param>
    /// <returns>Nombre de jobs supprimés</returns>
    Task<int> DeleteOldJobsAsync(DateTime olderThan, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Récupère les jobs qui semblent bloqués (en processing depuis trop longtemps)
    /// </summary>
    /// <param name="processingTimeout">Durée maximum de processing</param>
    /// <returns>Jobs probablement bloqués</returns>
    Task<IEnumerable<PublishingJobQueue>> GetStuckJobsAsync(TimeSpan processingTimeout);
    
    /// <summary>
    /// Réinitialise les jobs bloqués vers le status "Queued"
    /// </summary>
    /// <param name="processingTimeout">Durée maximum de processing</param>
    /// <returns>Nombre de jobs réinitialisés</returns>
    Task<int> ResetStuckJobsAsync(TimeSpan processingTimeout);
    
    /// <summary>
    /// Récupère l'historique des échecs pour un utilisateur
    /// </summary>
    /// <param name="userId">ID de l'utilisateur</param>
    /// <param name="daysBack">Nombre de jours dans le passé</param>
    /// <returns>Historique des échecs</returns>
    Task<IEnumerable<PublishingJobQueue>> GetFailureHistoryAsync(Guid userId, int daysBack = 30);
    
    /// <summary>
    /// Vérifie si un post a déjà un job en cours ou programmé pour une plateforme
    /// </summary>
    /// <param name="postId">ID du post</param>
    /// <param name="platform">Plateforme</param>
    /// <returns>True si un job existe déjà</returns>
    Task<bool> HasPendingJobForPostAsync(Guid postId, string platform);
    
    /// <summary>
    /// Annule tous les jobs en attente pour un post donné
    /// </summary>
    /// <param name="postId">ID du post</param>
    /// <param name="reason">Raison de l'annulation</param>
    /// <returns>Nombre de jobs annulés</returns>
    Task<int> CancelJobsForPostAsync(Guid postId, string reason);
}

/// <summary>
/// Statistiques de publication pour le monitoring
/// </summary>
public class PublishingStatistics
{
    public int TotalJobs { get; set; }
    public int CompletedJobs { get; set; }
    public int FailedJobs { get; set; }
    public int QueuedJobs { get; set; }
    public int ProcessingJobs { get; set; }
    public int CancelledJobs { get; set; }
    
    public double SuccessRate => TotalJobs > 0 ? (double)CompletedJobs / TotalJobs * 100 : 0;
    public double FailureRate => TotalJobs > 0 ? (double)FailedJobs / TotalJobs * 100 : 0;
    
    public Dictionary<string, int> JobsByPlatform { get; set; } = new();
    public Dictionary<string, int> ErrorsByType { get; set; } = new();
    
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public TimeSpan Period => ToDate - FromDate;
    
    public double AverageJobsPerDay => Period.TotalDays > 0 ? TotalJobs / Period.TotalDays : 0;
}