using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Posts;
using Publimatik.Marketing.Application.Services.Posts.DTOs;
using Publimatik.Marketing.Application.Services.Posts.Interfaces;
using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using System.Text.RegularExpressions;

namespace Publimatik.Marketing.Application.Services.Posts.Implementations
{
    /// <summary>
    /// Implémentation simplifiée du service de validation des posts
    /// </summary>
    public class PostValidationServiceSimple : IPostValidationServiceSimple
    {
        private readonly IPostRepository _postRepository;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<PostValidationServiceSimple> _logger;

        public PostValidationServiceSimple(
            IPostRepository postRepository,
            IUserRepository userRepository,
            ILogger<PostValidationServiceSimple> logger)
        {
            _postRepository = postRepository ?? throw new ArgumentNullException(nameof(postRepository));
            _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task ValidateUserPostLimitsAsync(Guid userId)
        {
            try
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                {
                    throw new UnauthorizedAccessException("Utilisateur non trouvé");
                }

                // Vérifier les limites de posts par jour/mois selon le plan
                var today = DateTime.UtcNow.Date;
                var monthStart = new DateTime(today.Year, today.Month, 1);
            
                // Simulation simple du comptage - dans un vrai scénario, utiliser le repository
                var allPosts = await _postRepository.GetAllAsync();
                var userPosts = allPosts.Where(p => p.UserId == userId).ToList();
            
                var postsToday = userPosts.Count(p => p.CreatedAt.Date == today);
                var postsThisMonth = userPosts.Count(p => p.CreatedAt >= monthStart);

                // Limites par défaut (peuvent être configurées selon le plan utilisateur)
                const int dailyLimit = 50;
                const int monthlyLimit = 1000;

                if (postsToday >= dailyLimit)
                {
                    throw new InvalidOperationException($"Limite quotidienne de {dailyLimit} posts atteinte");
                }

                if (postsThisMonth >= monthlyLimit)
                {
                    throw new InvalidOperationException($"Limite mensuelle de {monthlyLimit} posts atteinte");
                }

                _logger.LogInformation("Validation des limites utilisateur réussie pour {UserId}. Posts aujourd'hui: {PostsToday}, ce mois: {PostsThisMonth}", 
                    userId, postsToday, postsThisMonth);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la validation des limites pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task ValidateSchedulingAsync(DateTime scheduledFor)
        {
            var now = DateTime.UtcNow;
        
            if (scheduledFor <= now)
            {
                throw new ArgumentException("La date de programmation doit être dans le futur");
            }

            if (scheduledFor > now.AddYears(1))
            {
                throw new ArgumentException("La date de programmation ne peut pas être supérieure à 1 an");
            }

            // Vérifier que ce n'est pas un dimanche (exemple de règle métier)
            if (scheduledFor.DayOfWeek == DayOfWeek.Sunday)
            {
                _logger.LogWarning("Programmation un dimanche détectée: {ScheduledFor}", scheduledFor);
            }

            await Task.CompletedTask;
        }

        public async Task<ValidationResult> ValidateForPublishingAsync(Post post)
        {
            var result = new ValidationResult { IsValid = true };

            try
            {
                if (post == null)
                {
                    result.IsValid = false;
                    result.ErrorMessage = "Le post ne peut pas être null";
                    return result;
                }

                // Validation du contenu
                if (string.IsNullOrWhiteSpace(post.Content))
                {
                    result.IsValid = false;
                    result.ErrorMessage = "Le contenu du post est obligatoire";
                    return result;
                }

                if (post.Content.Length > 10000)
                {
                    result.IsValid = false;
                    result.ErrorMessage = "Le contenu du post ne peut pas dépasser 10000 caractères";
                    return result;
                }

                // Validation des plateformes
                if (post.PlatformStatuses == null || !post.PlatformStatuses.Any())
                {
                    result.IsValid = false;
                    result.ErrorMessage = "Au moins une plateforme doit être sélectionnée";
                    return result;
                }      

                // Validation de la programmation si applicable
                if (post.ScheduledFor.HasValue)
                {
                    await ValidateSchedulingAsync(post.ScheduledFor.Value);
                }

                // Validation du contenu sécurisé
                await ValidateContentSecurityAsync(post.Content);

                _logger.LogInformation("Validation réussie pour le post {PostId}", post.Id);
            }
            catch (Exception ex)
            {
                result.IsValid = false;
                result.ErrorMessage = ex.Message;
                _logger.LogError(ex, "Erreur lors de la validation du post {PostId}", post.Id);
            }

            return result;
        }

        public async Task ValidateContentSecurityAsync(string content)
        {
            if (string.IsNullOrEmpty(content))
            {
                return;
            }

            // Détecter les liens suspects
            var suspiciousPatterns = new[]
            {
                @"bit\.ly",
                @"tinyurl\.com",
                @"t\.co",
                @"goo\.gl"
            };

            foreach (var pattern in suspiciousPatterns)
            {
                if (Regex.IsMatch(content, pattern, RegexOptions.IgnoreCase))
                {
                    _logger.LogWarning("Lien raccourci détecté dans le contenu: {Pattern}", pattern);
                }
            }

            // Détecter le spam potentiel
            var spamKeywords = new[] { "URGENT", "GRATUIT", "CLIQUEZ ICI", "OFFRE LIMITÉE" };
            var upperContent = content.ToUpperInvariant();
        
            foreach (var keyword in spamKeywords)
            {
                if (upperContent.Contains(keyword))
                {
                    _logger.LogWarning("Mot-clé de spam potentiel détecté: {Keyword}", keyword);
                }
            }

            // Vérifier la densité des hashtags
            var hashtags = Regex.Matches(content, @"#\w+").Count;
            if (hashtags > 10)
            {
                throw new ArgumentException("Trop de hashtags dans le contenu (maximum 10)");
            }

            await Task.CompletedTask;
        }
    }
}
