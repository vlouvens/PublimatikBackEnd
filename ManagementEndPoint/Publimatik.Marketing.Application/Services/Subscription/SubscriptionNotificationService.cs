using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Subscriptions;
using Publimatik.Marketing.Application.Services.Subscription.Interfaces;
using Publimatik.Marketing.Application.Interfaces;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.ObjectPool;
using Publimatik.Marketing.Application.DTOs.Notifications;
using NotificationDto = Publimatik.Marketing.Application.DTOs.Notifications.NotificationDto;

namespace Publimatik.Marketing.Application.Services.Subscription
{
    /// <summary>
    /// Service de notifications pour les abonnements (SRP)
    /// </summary>
    public sealed class SubscriptionNotificationService : ISubscriptionNotificationService
    {
        private readonly INotificationService _notificationService;
        private readonly ILogger<SubscriptionNotificationService> _logger;
    
        // Constantes pour éviter les allocations répétées
        private const string CategorySubscription = "subscription";
        private const string CategoryPayment = "payment";
        private const string CategoryBilling = "billing";
        private const string ActionWelcome = "welcome";
        private const string ActionTrialExpiring = "trial_expiring";
        private const string ActionUpdatePaymentMethod = "update_payment_method";
        private const string ActionReactivateSubscription = "reactivate_subscription";
        private const string ActionExploreFeatures = "explore_features";
        private const string ActionDownloadInvoice = "download_invoice";
        private const string ActionManageSubscription = "manage_subscription";
    
        // Pool de dictionnaires pour réduire les allocations
        private static readonly ObjectPool<Dictionary<string, object>> DictionaryPool = 
            new DefaultObjectPool<Dictionary<string, object>>(
                new DictionaryPooledObjectPolicy<string, object>(), 100);

        public SubscriptionNotificationService(
            INotificationService notificationService,
            ILogger<SubscriptionNotificationService> logger)
        {
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<bool> SendWelcomeNotificationAsync(Guid userId, string planName)
        {
            if (userId == Guid.Empty) return false;
            if (string.IsNullOrWhiteSpace(planName)) return false;

            var data = DictionaryPool.Get();
            try
            {
                data["plan_name"] = planName;
                data["action"] = ActionWelcome;

                var notification = CreateNotificationRequest(
                    userId,
                    "subscription_welcome",
                    "Bienvenue !",
                    $"Votre abonnement {planName} est maintenant actif. Profitez de toutes les fonctionnalités !",
                    CategorySubscription,
                    "normal",
                    data
                );

                await _notificationService.SendNotificationAsync(notification, userId);

                LogInformation("Notification de bienvenue envoyée à l'utilisateur {UserId} pour le plan {PlanName}",
                    userId, planName);

                return true;
            }
            catch (Exception ex)
            {
                LogError(ex, "Erreur lors de l'envoi de la notification de bienvenue pour l'utilisateur {UserId}", userId);
                return false;
            }
            finally
            {
                data.Clear();
                DictionaryPool.Return(data);
            }
        }

        public async Task<bool> SendTrialExpirationWarningAsync(Guid userId, int daysRemaining)
        {
            if (userId == Guid.Empty || daysRemaining < 0) return false;

            var data = DictionaryPool.Get();
            try
            {
                data["days_remaining"] = daysRemaining;
                data["action"] = ActionTrialExpiring;

                var notification = CreateNotificationRequest(
                    userId,
                    "trial_expiration_warning",
                    "Votre période d'essai se termine bientôt",
                    $"Il vous reste {daysRemaining} jour{(daysRemaining > 1 ? "s" : "")} d'essai gratuit. Souscrivez maintenant pour continuer à profiter de nos services.",
                    CategorySubscription,
                    "high",
                    data
                );

                await _notificationService.SendNotificationAsync(notification, userId);

                LogInformation("Notification d'expiration d'essai envoyée à l'utilisateur {UserId} ({DaysRemaining} jours restants)",
                    userId, daysRemaining);

                return true;
            }
            catch (Exception ex)
            {
                LogError(ex, "Erreur lors de l'envoi de la notification d'expiration d'essai pour l'utilisateur {UserId}", userId);
                return false;
            }
            finally
            {
                data.Clear();
                DictionaryPool.Return(data);
            }
        }

        public async Task<bool> SendPaymentFailedNotificationAsync(Guid userId, string invoiceNumber, decimal amount)
        {
            if (userId == Guid.Empty || string.IsNullOrWhiteSpace(invoiceNumber) || amount < 0) return false;

            var data = DictionaryPool.Get();
            try
            {
                data["invoice_number"] = invoiceNumber;
                data["amount"] = amount;
                data["action"] = ActionUpdatePaymentMethod;

                var notification = CreateNotificationRequest(
                    userId,
                    "payment_failed",
                    "Échec de paiement",
                    $"Le paiement de {amount:C} pour la facture {invoiceNumber} a échoué. Veuillez mettre à jour votre méthode de paiement.",
                    CategoryPayment,
                    "high",
                    data
                );

                await _notificationService.SendNotificationAsync(notification, userId);

                LogInformation("Notification d'échec de paiement envoyée à l'utilisateur {UserId} pour la facture {InvoiceNumber}",
                    userId, invoiceNumber);

                return true;
            }
            catch (Exception ex)
            {
                LogError(ex, "Erreur lors de l'envoi de la notification d'échec de paiement pour l'utilisateur {UserId}", userId);
                return false;
            }
            finally
            {
                data.Clear();
                DictionaryPool.Return(data);
            }
        }

        public async Task<bool> SendSubscriptionCancelledNotificationAsync(Guid userId, DateTime endDate)
        {
            if (userId == Guid.Empty || endDate < DateTime.UtcNow) return false;

            var data = DictionaryPool.Get();
            try
            {
                data["end_date"] = endDate;
                data["action"] = ActionReactivateSubscription;

                var notification = CreateNotificationRequest(
                    userId,
                    "subscription_cancelled",
                    "Abonnement annulé",
                    $"Votre abonnement a été annulé et se terminera le {endDate:dd/MM/yyyy}. Vous pouvez le réactiver à tout moment.",
                    CategorySubscription,
                    "normal",
                    data
                );

                await _notificationService.SendNotificationAsync(notification, userId);

                LogInformation("Notification d'annulation d'abonnement envoyée à l'utilisateur {UserId}", userId);

                return true;
            }
            catch (Exception ex)
            {
                LogError(ex, "Erreur lors de l'envoi de la notification d'annulation d'abonnement pour l'utilisateur {UserId}", userId);
                return false;
            }
            finally
            {
                data.Clear();
                DictionaryPool.Return(data);
            }
        }

        public async Task<bool> SendPlanChangedNotificationAsync(Guid userId, string oldPlan, string newPlan)
        {
            if (userId == Guid.Empty || string.IsNullOrWhiteSpace(oldPlan) || string.IsNullOrWhiteSpace(newPlan)) 
                return false;

            var data = DictionaryPool.Get();
            try
            {
                data["old_plan"] = oldPlan;
                data["new_plan"] = newPlan;
                data["action"] = ActionExploreFeatures;

                var notification = CreateNotificationRequest(
                    userId,
                    "plan_changed",
                    "Plan modifié",
                    $"Votre plan a été changé de {oldPlan} vers {newPlan}. Les nouvelles fonctionnalités sont maintenant disponibles.",
                    CategorySubscription,
                    "normal",
                    data
                );

                await _notificationService.SendNotificationAsync(notification, userId);

                LogInformation("Notification de changement de plan envoyée à l'utilisateur {UserId} (de {OldPlan} vers {NewPlan})",
                    userId, oldPlan, newPlan);

                return true;
            }
            catch (Exception ex)
            {
                LogError(ex, "Erreur lors de l'envoi de la notification de changement de plan pour l'utilisateur {UserId}", userId);
                return false;
            }
            finally
            {
                data.Clear();
                DictionaryPool.Return(data);
            }
        }

        public async Task<bool> SendInvoiceAvailableNotificationAsync(Guid userId, string invoiceNumber, decimal amount)
        {
            if (userId == Guid.Empty || string.IsNullOrWhiteSpace(invoiceNumber) || amount < 0) return false;

            var data = DictionaryPool.Get();
            try
            {
                data["invoice_number"] = invoiceNumber;
                data["amount"] = amount;
                data["action"] = ActionDownloadInvoice;

                var notification = CreateNotificationRequest(
                    userId,
                    "invoice_available",
                    "Nouvelle facture disponible",
                    $"Votre facture {invoiceNumber} d'un montant de {amount:C} est disponible au téléchargement.",
                    CategoryBilling,
                    "low",
                    data
                );

                await _notificationService.SendNotificationAsync(notification, userId);

                LogInformation("Notification de facture disponible envoyée à l'utilisateur {UserId} pour la facture {InvoiceNumber}",
                    userId, invoiceNumber);

                return true;
            }
            catch (Exception ex)
            {
                LogError(ex, "Erreur lors de l'envoi de la notification de facture disponible pour l'utilisateur {UserId}", userId);
                return false;
            }
            finally
            {
                data.Clear();
                DictionaryPool.Return(data);
            }
        }

        public async Task<bool> SendRenewalReminderAsync(Guid userId, DateTime renewalDate, decimal amount)
        {
            if (userId == Guid.Empty || renewalDate < DateTime.UtcNow || amount < 0) return false;

            var data = DictionaryPool.Get();
            try
            {
                var daysUntilRenewal = (renewalDate.Date - DateTime.UtcNow.Date).Days;
            
                data["renewal_date"] = renewalDate;
                data["amount"] = amount;
                data["days_until_renewal"] = daysUntilRenewal;
                data["action"] = ActionManageSubscription;

                var notification = CreateNotificationRequest(
                    userId,
                    "renewal_reminder",
                    "Renouvellement d'abonnement",
                    $"Votre abonnement sera renouvelé automatiquement le {renewalDate:dd/MM/yyyy} pour {amount:C}.",
                    CategorySubscription,
                    "normal",
                    data
                );

                await _notificationService.SendNotificationAsync(notification, userId);

                LogInformation("Notification de rappel de renouvellement envoyée à l'utilisateur {UserId}", userId);

                return true;
            }
            catch (Exception ex)
            {
                LogError(ex, "Erreur lors de l'envoi de la notification de rappel de renouvellement pour l'utilisateur {UserId}", userId);
                return false;
            }
            finally
            {
                data.Clear();
                DictionaryPool.Return(data);
            }
        }

        public async Task<bool> SendPaymentMethodExpiringNotificationAsync(Guid userId, string last4Digits, DateTime expirationDate)
        {
            if (userId == Guid.Empty || string.IsNullOrWhiteSpace(last4Digits) || last4Digits.Length != 4) 
                return false;

            var data = DictionaryPool.Get();
            try
            {
                data["last4_digits"] = last4Digits;
                data["expiration_date"] = expirationDate;
                data["action"] = ActionUpdatePaymentMethod;

                var notification = CreateNotificationRequest(
                    userId,
                    "payment_method_expiring",
                    "Carte de crédit expirant bientôt",
                    $"Votre carte se terminant par {last4Digits} expire le {expirationDate:MM/yyyy}. Veuillez la mettre à jour.",
                    CategoryPayment,
                    "high",
                    data
                );

                await _notificationService.SendNotificationAsync(notification, userId);

                LogInformation("Notification d'expiration de méthode de paiement envoyée à l'utilisateur {UserId}", userId);

                return true;
            }
            catch (Exception ex)
            {
                LogError(ex, "Erreur lors de l'envoi de la notification d'expiration de méthode de paiement pour l'utilisateur {UserId}", userId);
                return false;
            }
            finally
            {
                data.Clear();
                DictionaryPool.Return(data);
            }
        }

        public async Task<List<NotificationDto>> GetSubscriptionNotificationsAsync(Guid userId, int limit = 20)
        {
            if (userId == Guid.Empty || limit <= 0) return new List<NotificationDto>();

            try
            {
                var categories = new[] { CategorySubscription, CategoryPayment, CategoryBilling };
                var notifications = await _notificationService.GetUserNotificationsByCategoriesAsync(userId, categories, limit);

                var result = new List<NotificationDto>(notifications.Count());
                foreach (var n in notifications)
                {
                    if (n is NotificationDto dto)
                    {
                        result.Add(dto);
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                LogError(ex, "Erreur lors de la récupération des notifications d'abonnement pour l'utilisateur {UserId}", userId);
                throw;
            }
        }

        public async Task<bool> MarkNotificationAsReadAsync(Guid userId, Guid notificationId)
        {
            if (userId == Guid.Empty || notificationId == Guid.Empty) return false;

            try
            {
                await _notificationService.MarkAsReadAsync(notificationId, userId);

                LogInformation("Notification {NotificationId} marquée comme lue pour l'utilisateur {UserId}",
                    notificationId, userId);

                return true;
            }
            catch (Exception ex)
            {
                LogError(ex, "Erreur lors du marquage de la notification {NotificationId} comme lue pour l'utilisateur {UserId}",
                    notificationId, userId);
                return false;
            }
        }

        public async Task SendSubscriptionNotificationAsync(Guid userId, SubscriptionNotificationDto notification)
        {
            if (userId == Guid.Empty || notification == null)
                throw new ArgumentException("UserId et notification requis");

            var createDto = new CreateNotificationDto
            {
                UserId = userId,
                Title = notification.Title ?? "Notification d'abonnement",
                Message = notification.Message ?? string.Empty,
                Type = notification.Type ?? "subscription_update",
                Category = notification.Category ?? CategorySubscription,
                Priority = notification.Priority ?? "normal",
                Data = notification.Data
            };

            await _notificationService.CreateNotificationAsync(createDto);
        }

        public async Task SendPaymentFailureNotificationsAsync()
        {
            // Cette méthode serait typiquement appelée par un job planifié
            // Pour l'instant, nous implémentons une version simplifiée
            try
            {
                LogInformation("Traitement des notifications d'échec de paiement démarré");
            
                // TODO: Récupérer la liste des paiements échoués depuis le service de paiement
                // TODO: Pour chaque échec, envoyer une notification
            
                await Task.CompletedTask;
            
                LogInformation("Traitement des notifications d'échec de paiement terminé");
            }
            catch (Exception ex)
            {
                LogError(ex, "Erreur lors du traitement des notifications d'échec de paiement");
                throw;
            }
        }

        public async Task SendSubscriptionChangeNotificationAsync(Guid userId, string changeType, string oldPlan, string newPlan)
        {
            if (userId == Guid.Empty || string.IsNullOrWhiteSpace(changeType))
                throw new ArgumentException("UserId et changeType requis");

            var message = changeType.ToLowerInvariant() switch
            {
                "upgrade" => $"Félicitations ! Vous êtes passé de {oldPlan} à {newPlan}. Profitez de vos nouvelles fonctionnalités !",
                "downgrade" => $"Votre plan a été modifié de {oldPlan} à {newPlan}. Certaines fonctionnalités peuvent être limitées.",
                _ => $"Votre abonnement a été modifié de {oldPlan} à {newPlan}."
            };

            var data = DictionaryPool.Get();
            try
            {
                data["change_type"] = changeType;
                data["old_plan"] = oldPlan ?? string.Empty;
                data["new_plan"] = newPlan ?? string.Empty;
                data["action"] = ActionExploreFeatures;

                var notification = CreateNotificationRequest(
                    userId,
                    $"subscription_{changeType.ToLowerInvariant()}",
                    "Modification d'abonnement",
                    message,
                    CategorySubscription,
                    "normal",
                    data
                );

                await _notificationService.SendNotificationAsync(notification, userId);
            }
            finally
            {
                data.Clear();
                DictionaryPool.Return(data);
            }
        }

        public async Task SendCancellationConfirmationAsync(Guid userId, string reason, DateTime effectiveDate)
        {
            if (userId == Guid.Empty)
                throw new ArgumentException("UserId requis");

            var data = DictionaryPool.Get();
            try
            {
                data["reason"] = reason ?? "Non spécifiée";
                data["effective_date"] = effectiveDate;
                data["action"] = ActionReactivateSubscription;

                var notification = CreateNotificationRequest(
                    userId,
                    "subscription_cancellation_confirmed",
                    "Confirmation d'annulation",
                    $"Votre demande d'annulation a été confirmée. Votre accès restera actif jusqu'au {effectiveDate:dd/MM/yyyy}.",
                    CategorySubscription,
                    "normal",
                    data
                );

                await _notificationService.SendNotificationAsync(notification, userId);
            }
            finally
            {
                data.Clear();
                DictionaryPool.Return(data);
            }
        }

        public async Task SendTrialExpirationRemindersAsync()
        {
            try
            {
                LogInformation("Traitement des rappels d'expiration d'essai démarré");
            
                // TODO: Récupérer la liste des essais expirant bientôt depuis le service d'abonnement
                // TODO: Pour chaque essai, envoyer un rappel approprié selon le nombre de jours restants
            
                await Task.CompletedTask;
            
                LogInformation("Traitement des rappels d'expiration d'essai terminé");
            }
            catch (Exception ex)
            {
                LogError(ex, "Erreur lors du traitement des rappels d'expiration d'essai");
                throw;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static CreateNotificationDto CreateNotificationRequest(
            Guid userId,
            string type,
            string title,
            string message,
            string category,
            string priority,
            Dictionary<string, object> data)
        {
            return new CreateNotificationDto
            {
                UserId = userId,
                Type = type,
                Title = title,
                Message = message,
                Category = category,
                Priority = priority,
                Data = data
            };
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void LogInformation(string message, params object[] args)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(message, args);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void LogError(Exception ex, string message, params object[] args)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, message, args);
            }
        }

    }

    // Pool d'objets pour les dictionnaires
    internal class DictionaryPooledObjectPolicy<TKey, TValue> : PooledObjectPolicy<Dictionary<TKey, TValue>>
    {
        public override Dictionary<TKey, TValue> Create() => new Dictionary<TKey, TValue>(16);

        public override bool Return(Dictionary<TKey, TValue> obj)
        {
            obj.Clear();
            return true;
        }
    }

    // Classe d'extensions pour ObjectPool si nécessaire
    internal static class ObjectPool
    {
        public static DefaultObjectPool<T> Create<T>(PooledObjectPolicy<T> policy, int maximumRetained) 
            where T : class
        {
            return new DefaultObjectPool<T>(policy, maximumRetained);
        }
    }
}
