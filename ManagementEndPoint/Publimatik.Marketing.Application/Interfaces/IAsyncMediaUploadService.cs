using Publimatik.Marketing.Domain.Entities;

namespace Publimatik.Marketing.Application.Interfaces
{
    /// <summary>
    /// Interface pour le service de traitement asynchrone des médias
    /// </summary>
    public interface IAsyncMediaUploadService
    {
        Task<string> InitiateUploadAsync(Guid userId, string fileName, string contentType, long fileSize);
        Task<bool> UploadChunkAsync(string sessionId, int chunkIndex, byte[] chunkData);
        Task<MediaUpload?> CompleteUploadAsync(string sessionId);
        Task<MediaUpload?> GetUploadStatusAsync(string sessionIdOrMediaId);
        Task<bool> CancelUploadAsync(string sessionId);
        Task<string> GetDownloadUrlAsync(Guid mediaId, TimeSpan validFor);
    }
}
