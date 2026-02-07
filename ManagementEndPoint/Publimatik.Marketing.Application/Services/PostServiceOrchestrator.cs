using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Common;
using Publimatik.Marketing.Application.DTOs.Posts;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Application.Services.Posts.DTOs;
using Publimatik.Marketing.Application.Services.Posts.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using PostPublishingResultApplication = Publimatik.Marketing.Application.Interfaces.PostPublishingResult;
using PostSchedulingResultApplication = Publimatik.Marketing.Application.Interfaces.PostSchedulingResult;

namespace Publimatik.Marketing.Application.Services
{
    /// <summary>
    /// Service orchestrateur conforme à l'interface IPostService existante
    /// Utilise les services spécialisés en interne
    /// </summary>
    public class PostServiceOrchestrator : IPostService
    {
        private readonly IPostRepository _postRepository;
        private readonly IPostValidationService _validationService;
        private readonly IPostSecurityService _securityService;
        private readonly IPostWorkflowService _workflowService;
        private readonly IPostQueryService _queryService;
        private readonly IPostCommandService _commandService;
        private readonly ILogger<PostServiceOrchestrator> _logger;

        public PostServiceOrchestrator(
            IPostRepository postRepository,
            IPostValidationService validationService,
            IPostSecurityService securityService,
            IPostWorkflowService workflowService,
            IPostQueryService queryService,
            IPostCommandService commandService,
            ILogger<PostServiceOrchestrator> logger)
        {
            _postRepository = postRepository;
            _validationService = validationService;
            _securityService = securityService;
            _workflowService = workflowService;
            _queryService = queryService;
            _commandService = commandService;
            _logger = logger;
        }

        #region IPostService Implementation

        public async Task<PagedResult<PostDto>> GetPostsAsync(
            Guid userId, 
            int page = 1, 
            int pageSize = 10,
            string? status = null, 
            string? platform = null, 
            DateTime? startDate = null, 
            DateTime? endDate = null,
            string? search = null, 
            string? sortBy = null, 
            string? sortDirection = "desc")
        {
            try
            {
                _logger.LogDebug("Getting posts for user {UserId} with filters", userId);

                return await _queryService.GetPostsAsync(userId, page, pageSize, status, platform, 
                    startDate, endDate, search, sortBy, sortDirection);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting posts for user {UserId}", userId);
                throw;
            }
        }

        public async Task<PostDto?> GetPostByIdAsync(Guid id, Guid userId)
        {
            try
            {
                _logger.LogDebug("Getting post {PostId} for user {UserId}", id, userId);
                return await _queryService.GetPostByIdAsync(id, userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting post {PostId} for user {UserId}", id, userId);
                throw;
            }
        }

        public async Task<PostDto> CreatePostAsync(Guid userId, CreatePostDto request)
        {
            try
            {
                _logger.LogInformation("Creating post for user {UserId}", userId);

                // Utilisation directe du service de commandes
                var post = await _commandService.CreatePostAsync(userId, request);
                return post;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating post for user {UserId}", userId);
                throw;
            }
        }

        public async Task<PostDto?> UpdatePostAsync(Guid id, Guid userId, UpdatePostRequest request)
        {
            try
            {
                _logger.LogInformation("Updating post {PostId} for user {UserId}", id, userId);

                // Utilisation directe du service de commandes
                var post = await _commandService.UpdatePostAsync(id, userId, request);
                return post;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating post {PostId} for user {UserId}", id, userId);
                throw;
            }
        }

        public async Task<bool> DeletePostAsync(Guid id, Guid userId)
        {
            try
            {
                _logger.LogInformation("Deleting post {PostId} for user {UserId}", id, userId);
                return await _commandService.DeletePostAsync(id, userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting post {PostId} for user {UserId}", id, userId);
                throw;
            }
        }

        public async Task<PostDto?> DuplicatePostAsync(Guid id, Guid userId, string newTitle)
        {
            try
            {
                _logger.LogInformation("Duplicating post {PostId} for user {UserId}", id, userId);
                return await _commandService.DuplicatePostAsync(id, userId, newTitle);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error duplicating post {PostId} for user {UserId}", id, userId);
                throw;
            }
        }

        public async Task<PagedResult<PostDto>> GetScheduledPostsAsync(Guid userId, int page = 1, int pageSize = 20)
        {
            try
            {
                _logger.LogDebug("Getting scheduled posts for user {UserId}", userId);
                return await _queryService.GetScheduledPostsAsync(userId, page, pageSize);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting scheduled posts for user {UserId}", userId);
                throw;
            }
        }

        public async Task<PagedResult<PostDto>> GetPostsByDateRangeAsync(Guid userId, DateTime startDate, DateTime endDate, int page = 1, int pageSize = 20)
        {
            try
            {
                _logger.LogDebug("Getting posts by date range for user {UserId}", userId);
                return await _queryService.GetPostsByDateRangeAsync(userId, startDate, endDate, page, pageSize);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting posts by date range for user {UserId}", userId);
                throw;
            }
        }

        public async Task<PostStatsDto> GetPostStatsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null)
        {
            try
            {
                _logger.LogDebug("Getting post stats for user {UserId}", userId);
                return await _queryService.GetPostStatsAsync(userId, startDate, endDate);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting post stats for user {UserId}", userId);
                throw;
            }
        }

        public async Task<List<PostDto>> GetPostsByTagAsync(Guid userId, string tag, int limit = 50)
        {
            try
            {
                _logger.LogDebug("Getting posts by tag {Tag} for user {UserId}", tag, userId);
                return await _queryService.GetPostsByTagAsync(userId, tag, limit);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting posts by tag {Tag} for user {UserId}", tag, userId);
                throw;
            }
        }

        public async Task<List<string>> GetPopularTagsAsync(Guid userId, int limit = 20)
        {
            try
            {
                _logger.LogDebug("Getting popular tags for user {UserId}", userId);
                return await _queryService.GetPopularTagsAsync(userId, limit);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting popular tags for user {UserId}", userId);
                throw;
            }
        }

        public async Task<bool> PublishPostAsync(Guid id, Guid userId)
        {
            try
            {
                _logger.LogInformation("Publishing post {PostId} for user {UserId}", id, userId);
               // var result = await _commandService.PublishPostNowAsync(id, userId);
               // return result.Success;
               return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error publishing post {PostId} for user {UserId}", id, userId);
                throw;
            }
        }

        public async Task<bool> CancelScheduledPostAsync(Guid id, Guid userId)
        {
            try
            {
                _logger.LogInformation("Cancelling scheduled post {PostId} for user {UserId}", id, userId);
                return await _commandService.CancelScheduledPostAsync(id, userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cancelling scheduled post {PostId} for user {UserId}", id, userId);
                throw;
            }
        }

        public async Task<PostPublishingResultApplication> PublishPostNowAsync(Guid id, Guid userId)
        {
            try
            {
                _logger.LogInformation("Publishing post now {PostId} for user {UserId}", id, userId);

                //var result = await _commandService.PublishPostNowAsync(id, userId);

                //// Conversion vers l'interface attendue
                //return new PostPublishingResultApplication
                //{
                //    Success = result.Success,
                //    SuccessfulPublications = result.SuccessfulPublications,
                //    TotalPlatforms = result.TotalPlatforms,
                //    PlatformResults = result.PlatformResults,
                //    GeneralError = result.GeneralError
                //};
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error publishing post now {PostId} for user {UserId}", id, userId);
                return new PostPublishingResultApplication
                {
                    Success = false,
                    GeneralError = ex.Message
                };
            }
        }

        public async Task<PostSchedulingResultApplication> SchedulePostAsync(Guid id, Guid userId, DateTime scheduledFor, List<string>? platforms = null)
        {
            try
            {
                _logger.LogInformation("Scheduling post {PostId} for {ScheduledFor} by user {UserId}", id, scheduledFor, userId);

                //var result = await _commandService.SchedulePostAsync(id, userId, scheduledFor, platforms);

                // Conversion vers l'interface attendue
                //return new PostSchedulingResultApplication
                //{
                //    Success = result.Success,
                //    ScheduledFor = result.ScheduledFor,
                //    ScheduledPlatforms = result.ScheduledPlatforms,
                //    FailedPlatforms = result.FailedPlatforms,
                //    ErrorMessage = result.ErrorMessage
                //};
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error scheduling post {PostId} for user {UserId}", id, userId);
                return new PostSchedulingResultApplication
                {
                    Success = false,
                    ErrorMessage = ex.Message,
                    ScheduledFor = scheduledFor
                };
            }
        }

        #endregion

        #region Méthodes d'interface explicites - Implémentations complètes et sécurisées

        /// <summary>
        /// Implémentation explicite pour éviter les conflits de types
        /// </summary>
        async Task<Publimatik.Marketing.Application.DTOs.Posts.PostStatsDto> IPostService.GetPostStatsAsync(Guid userId, DateTime? startDate, DateTime? endDate)
        {
            try
            {
                _logger.LogDebug("Getting post stats for user {UserId} with explicit interface implementation", userId);
                return await _queryService.GetPostStatsAsync(userId, startDate, endDate);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting post stats for user {UserId} in explicit implementation", userId);
                throw;
            }
        }

        /// <summary>
        /// Implémentation explicite pour PublishPostNowAsync avec le bon type de retour
        /// </summary>
        async Task<PostPublishingResultApplication> IPostService.PublishPostNowAsync(Guid id, Guid userId)
        {
            return await PublishPostNowAsync(id, userId);
        }

        /// <summary>
        /// Implémentation explicite pour SchedulePostAsync avec le bon type de retour
        /// </summary>
        async Task<PostSchedulingResultApplication> IPostService.SchedulePostAsync(Guid id, Guid userId, DateTime scheduledFor, List<string>? platforms)
        {
            return await SchedulePostAsync(id, userId, scheduledFor, platforms);
        }

        #endregion
    }
}
