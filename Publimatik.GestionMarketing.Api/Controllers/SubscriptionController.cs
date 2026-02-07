using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.Marketing.Application.DTOs.Subscriptions;
using Publimatik.Marketing.Application.DTOs.Common;
using Publimatik.Marketing.Application.Interfaces;
using Stripe;
using System.Security.Claims;
using System.Text.Json;

namespace Publimatik.GestionMarketing.Api.Controllers;

/// <summary>
/// 💳 ContrôlUS d'abonnements avec intégration Stripe complète
/// </summary>
[ApiController]
[Route("api/subscriptions")]
[Authorize]
[Tags("💳 Subscriptions")]
public class SubscriptionController : ControllerBase
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly ILogger<SubscriptionController> _logger;
    private readonly IConfiguration _configuration;

    public SubscriptionController(
        ISubscriptionService subscriptionService, 
        ILogger<SubscriptionController> logger,
        IConfiguration configuration)
    {
        _subscriptionService = subscriptionService;
        _logger = logger;
        _configuration = configuration;
    }

    // ===== Gestion des abonnements de base =====

    /// <summary>
    /// 📋 Récupérer le statut de l'abonnement actuel
    /// </summary>
    [HttpGet("status")]
    [ProducesResponseType(typeof(SubscriptionStatusResponse), 200)]
    public async Task<ActionResult<SubscriptionStatusResponse>> GetSubscriptionStatus()
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _subscriptionService.GetSubscriptionStatusAsync(userId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la récupération du statut d'abonnement");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    /// <summary>
    /// 📋 Récupérer les détails complets de l'abonnement Stripe
    /// </summary>
    [HttpGet("details")]
    [ProducesResponseType(typeof(StripeSubscriptionDetailsDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<StripeSubscriptionDetailsDto>> GetSubscriptionDetails()
    {
        try
        {
            var userId = GetCurrentUserId();
            var details = await _subscriptionService.GetStripeSubscriptionDetailsAsync(userId);
            
            if (details == null)
                return NotFound("Aucun abonnement trouvé");

            return Ok(details);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la récupération des détails d'abonnement");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    // ===== Création et gestion d'abonnements =====

    /// <summary>
    /// ✨ Créer un nouvel abonnement Stripe avec essai gratuit
    /// </summary>
    [HttpPost("create")]
    [ProducesResponseType(typeof(StripeSubscriptionDetailsDto), 201)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<StripeSubscriptionDetailsDto>> CreateSubscription([FromBody] CreateStripeSubscriptionDto request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _subscriptionService.CreateStripeSubscriptionAsync(userId, request);
            
            _logger.LogInformation("Nouvel abonnement Stripe créé pour l'utilisatUS: {UserId}, Plan: {PlanId}", userId, request.PlanId);
            return CreatedAtAction(nameof(GetSubscriptionDetails), result);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "UtilisatUS introuvable" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "ErrUS Stripe lors de la création d'abonnement");
            return BadRequest(new { message = "ErrUS de paiement", details = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la création de l'abonnement");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    /// <summary>
    /// 🔄 Changer de plan d'abonnement
    /// </summary>
    [HttpPut("change-plan")]
    [ProducesResponseType(typeof(StripeSubscriptionDetailsDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<StripeSubscriptionDetailsDto>> ChangePlan([FromBody] ChangePlanDto request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _subscriptionService.ChangePlanAsync(userId, request);
            
            _logger.LogInformation("Plan changé pour l'utilisatUS {UserId}: {NewPlan}", userId, request.NewPlanId);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "ErrUS Stripe lors du changement de plan");
            return BadRequest(new { message = "ErrUS de paiement", details = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors du changement de plan");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    /// <summary>
    /// 📅 Changer la fréquence de facturation (mensuel ↔ annuel)
    /// </summary>
    [HttpPut("change-billing-frequency")]
    [ProducesResponseType(typeof(StripeSubscriptionDetailsDto), 200)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<StripeSubscriptionDetailsDto>> ChangeBillingFrequency([FromBody] ChangeBillingFrequencyDto request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _subscriptionService.ChangeBillingFrequencyAsync(userId, request);
            
            _logger.LogInformation("Fréquence de facturation changée pour l'utilisatUS {UserId}: {NewFrequency}", userId, request.NewBillingInterval);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "ErrUS Stripe lors du changement de fréquence");
            return BadRequest(new { message = "ErrUS de paiement", details = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors du changement de fréquence");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    /// <summary>
    /// ❌ Annuler l'abonnement avec options avancées
    /// </summary>
    [HttpPost("cancel")]
    [ProducesResponseType(typeof(SubscriptionOperationResponse), 200)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<SubscriptionOperationResponse>> CancelSubscription([FromBody] CancelSubscriptionDto request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _subscriptionService.CancelSubscriptionAsync(userId, request);
            
            _logger.LogInformation("Abonnement annulé pour l'utilisatUS {UserId}, Immédiat: {Immediate}", userId, request.ImmediateCancel);
            return Ok(result);
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "ErrUS Stripe lors de l'annulation");
            return BadRequest(new { message = "ErrUS lors de l'annulation", details = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de l'annulation de l'abonnement");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    /// <summary>
    /// 🔄 Réactiver un abonnement annulé
    /// </summary>
    [HttpPost("reactivate")]
    [ProducesResponseType(typeof(StripeSubscriptionDetailsDto), 200)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<StripeSubscriptionDetailsDto>> ReactivateSubscription([FromBody] ReactivateSubscriptionRequest? request = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _subscriptionService.ReactivateSubscriptionAsync(userId, request?.Reason);
            
            _logger.LogInformation("Abonnement réactivé pour l'utilisatUS {UserId}", userId);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la réactivation de l'abonnement");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    // ===== Gestion des plans =====

    /// <summary>
    /// 📋 Récupérer tous les plans disponibles
    /// </summary>
    [HttpGet("plans")]
    [ProducesResponseType(typeof(List<SubscriptionPlanDetailsDto>), 200)]
    public async Task<ActionResult<List<SubscriptionPlanDetailsDto>>> GetAvailablePlans()
    {
        try
        {
            var plans = await _subscriptionService.GetAvailablePlansAsync();
            return Ok(plans);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la récupération des plans");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    /// <summary>
    /// 📋 Récupérer un plan spécifique
    /// </summary>
    [HttpGet("plans/{planId}")]
    [ProducesResponseType(typeof(SubscriptionPlanDetailsDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<SubscriptionPlanDetailsDto>> GetPlan(Guid planId)
    {
        try
        {
            var plan = await _subscriptionService.GetPlanAsync(planId);
            if (plan == null)
                return NotFound($"Plan {planId} introuvable");

            return Ok(plan);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la récupération du plan {PlanId}", planId);
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    // ===== Gestion des essais gratuits =====

    /// <summary>
    /// 🆓 Démarrer un essai gratuit
    /// </summary>
    [HttpPost("trial/start")]
    [ProducesResponseType(typeof(TrialInfoDto), 201)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<TrialInfoDto>> StartTrial([FromBody] StartTrialRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var trialInfo = await _subscriptionService.StartTrialAsync(userId, request.PlanId, request.TrialDays);
            
            _logger.LogInformation("Essai démarré pour l'utilisatUS {UserId}, Plan: {PlanId}, Durée: {Days} jours", 
                userId, request.PlanId, request.TrialDays);
            return CreatedAtAction(nameof(GetSubscriptionDetails), trialInfo);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors du démarrage d'essai");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    /// <summary>
    /// ⏰ Prolonger un essai gratuit
    /// </summary>
    [HttpPost("trial/extend")]
    [ProducesResponseType(typeof(TrialInfoDto), 200)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<TrialInfoDto>> ExtendTrial([FromBody] ExtendTrialRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var trialInfo = await _subscriptionService.ExtendTrialAsync(userId, request.AdditionalDays, request.Reason);
            
            _logger.LogInformation("Essai prolongé pour l'utilisatUS {UserId}, Jours supplémentaires: {Days}", 
                userId, request.AdditionalDays);
            return Ok(trialInfo);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la prolongation d'essai");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    /// <summary>
    /// 💳 Convertir l'essai en abonnement payant
    /// </summary>
    [HttpPost("trial/convert")]
    [ProducesResponseType(typeof(StripeSubscriptionDetailsDto), 200)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<StripeSubscriptionDetailsDto>> ConvertTrial([FromBody] ConvertTrialRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var subscription = await _subscriptionService.ConvertTrialToSubscriptionAsync(userId, request.PaymentMethodId);
            
            _logger.LogInformation("Essai converti en abonnement pour l'utilisatUS {UserId}", userId);
            return Ok(subscription);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "ErrUS Stripe lors de la conversion d'essai");
            return BadRequest(new { message = "ErrUS de paiement", details = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la conversion d'essai");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    // ===== Gestion des méthodes de paiement =====

    /// <summary>
    /// 💳 Récupérer les méthodes de paiement
    /// </summary>
    [HttpGet("payment-methods")]
    [ProducesResponseType(typeof(List<PaymentMethodDto>), 200)]
    public async Task<ActionResult<List<PaymentMethodDto>>> GetPaymentMethods()
    {
        try
        {
            var userId = GetCurrentUserId();
            var paymentMethods = await _subscriptionService.GetPaymentMethodsAsync(userId);
            return Ok(paymentMethods);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la récupération des méthodes de paiement");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    /// <summary>
    /// ➕ Ajouter une méthode de paiement
    /// </summary>
    [HttpPost("payment-methods")]
    [ProducesResponseType(typeof(PaymentMethodDto), 201)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<PaymentMethodDto>> AddPaymentMethod([FromBody] AddPaymentMethodRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var paymentMethod = await _subscriptionService.AddPaymentMethodAsync(userId, request.PaymentMethodId);
            
            _logger.LogInformation("Méthode de paiement ajoutée pour l'utilisatUS {UserId}", userId);
            return CreatedAtAction(nameof(GetPaymentMethods), paymentMethod);
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "ErrUS Stripe lors de l'ajout de méthode de paiement");
            return BadRequest(new { message = "ErrUS de paiement", details = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de l'ajout de méthode de paiement");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    /// <summary>
    /// ⭐ Définir une méthode de paiement par défaut
    /// </summary>
    [HttpPut("payment-methods/{paymentMethodId}/set-default")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> SetDefaultPaymentMethod(string paymentMethodId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var success = await _subscriptionService.SetDefaultPaymentMethodAsync(userId, paymentMethodId);
            
            if (!success)
                return BadRequest("Impossible de définir cette méthode comme défaut");

            _logger.LogInformation("Méthode de paiement par défaut définie pour l'utilisatUS {UserId}", userId);
            return Ok(new { message = "Méthode de paiement par défaut mise à jour" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la définition de méthode par défaut");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    /// <summary>
    /// ❌ Supprimer une méthode de paiement
    /// </summary>
    [HttpDelete("payment-methods/{paymentMethodId}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> RemovePaymentMethod(string paymentMethodId)
    {
        try
        {
            var userId = GetCurrentUserId();
            var success = await _subscriptionService.RemovePaymentMethodAsync(userId, paymentMethodId);
            
            if (!success)
                return BadRequest("Impossible de supprimer cette méthode de paiement");

            _logger.LogInformation("Méthode de paiement supprimée pour l'utilisatUS {UserId}", userId);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la suppression de méthode de paiement");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    // ===== Gestion des factures =====

    /// <summary>
    /// 🧾 Récupérer les factures
    /// </summary>
    [HttpGet("invoices")]
    [ProducesResponseType(typeof(List<InvoiceDto>), 200)]
    public async Task<ActionResult<List<InvoiceDto>>> GetInvoices([FromQuery] int limit = 10)
    {
        try
        {
            var userId = GetCurrentUserId();
            var invoices = await _subscriptionService.GetInvoicesAsync(userId, limit);
            return Ok(invoices);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la récupération des factures");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    /// <summary>
    /// 🧾 Récupérer une facture spécifique
    /// </summary>
    [HttpGet("invoices/{invoiceId}")]
    [ProducesResponseType(typeof(InvoiceDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<InvoiceDto>> GetInvoice(string invoiceId)
    {
        try
        {
            var invoice = await _subscriptionService.GetInvoiceAsync(invoiceId);
            if (invoice == null)
                return NotFound($"Facture {invoiceId} introuvable");

            return Ok(invoice);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la récupération de la facture {InvoiceId}", invoiceId);
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    /// <summary>
    /// 📄 Télécharger le PDF d'une facture
    /// </summary>
    [HttpGet("invoices/{invoiceId}/pdf")]
    [ProducesResponseType(typeof(FileResult), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetInvoicePdf(string invoiceId)
    {
        try
        {
            var pdfData = await _subscriptionService.GetInvoicePdfAsync(invoiceId);
            if (pdfData == null)
                return NotFound($"PDF de facture {invoiceId} introuvable");

            return File(pdfData, "application/pdf", $"facture-{invoiceId}.pdf");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors du téléchargement du PDF de facture {InvoiceId}", invoiceId);
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    /// <summary>
    /// 🔄 Relancer le paiement d'une facture
    /// </summary>
    [HttpPost("invoices/{invoiceId}/retry")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> RetryInvoicePayment(string invoiceId)
    {
        try
        {
            var success = await _subscriptionService.RetryInvoicePaymentAsync(invoiceId);
            if (!success)
                return BadRequest("Impossible de relancer le paiement de cette facture");

            _logger.LogInformation("Paiement de facture relancé: {InvoiceId}", invoiceId);
            return Ok(new { message = "Paiement relancé avec succès" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la relance de paiement de facture {InvoiceId}", invoiceId);
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    // ===== Métriques et utilisation =====

    /// <summary>
    /// 📊 Récupérer l'utilisation des fonctionnalités
    /// </summary>
    [HttpGet("usage")]
    [ProducesResponseType(typeof(List<SubscriptionUsageDto>), 200)]
    public async Task<ActionResult<List<SubscriptionUsageDto>>> GetFeatureUsage()
    {
        try
        {
            var userId = GetCurrentUserId();
            var usage = await _subscriptionService.GetFeatureUsageAsync(userId);
            return Ok(usage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la récupération de l'utilisation");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    /// <summary>
    /// 🔍 Vérifier l'accessibilité d'une fonctionnalité
    /// </summary>
    [HttpGet("can-use/{featureName}")]
    [ProducesResponseType(typeof(FeatureAccessResponse), 200)]
    public async Task<ActionResult<FeatureAccessResponse>> CanUseFeature(string featureName)
    {
        try
        {
            var userId = GetCurrentUserId();
            var canUse = await _subscriptionService.CanUseFeatureAsync(userId, featureName);
            var limits = await _subscriptionService.GetPlanLimitsAsync(userId);
            var usage = await _subscriptionService.GetFeatureUsageAsync(userId);
            
            var featureUsage = usage.FirstOrDefault(u => u.FeatureName == featureName);
            
            return Ok(new FeatureAccessResponse
            {
                CanUse = canUse,
                FeatureName = featureName,
                CurrentUsage = featureUsage?.CurrentUsage ?? 0,
                Limit = limits.GetValueOrDefault(featureName, -1),
                UsagePercentage = featureUsage?.UsagePercentage ?? 0
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la vérification d'accessibilité de fonctionnalité {FeatureName}", featureName);
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    // ===== Promotions =====

    /// <summary>
    /// 🎫 Appliquer un code promotionnel
    /// </summary>
    [HttpPost("apply-promo")]
    [ProducesResponseType(typeof(PromotionDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<PromotionDto>> ApplyPromotionCode([FromBody] ApplyPromoCodeRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var promotion = await _subscriptionService.ApplyPromotionCodeAsync(userId, request.PromoCode);
            
            if (promotion == null)
                return NotFound("Code promotionnel invalide ou expiré");

            _logger.LogInformation("Code promotionnel appliqué pour l'utilisatUS {UserId}: {PromoCode}", userId, request.PromoCode);
            return Ok(promotion);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de l'application du code promotionnel");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    /// <summary>
    /// 🎁 Récupérer les promotions disponibles
    /// </summary>
    [HttpGet("promotions")]
    [ProducesResponseType(typeof(List<PromotionDto>), 200)]
    public async Task<ActionResult<List<PromotionDto>>> GetAvailablePromotions()
    {
        try
        {
            var userId = GetCurrentUserId();
            var promotions = await _subscriptionService.GetAvailablePromotionsAsync(userId);
            return Ok(promotions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la récupération des promotions");
            return StatusCode(500, new { message = "ErrUS interne du servUS" });
        }
    }

    // ===== Webhooks Stripe =====

    /// <summary>
    /// 🔗 Webhook Stripe pour les événements de paiement
    /// </summary>
    [HttpPost("webhook")]
    [AllowAnonymous]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> StripeWebhook()
    {
        try
        {
            var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();
            var stripeSignature = Request.Headers["Stripe-Signature"];
            var webhookSecret = _configuration["Stripe:WebhookSecret"];

            if (string.IsNullOrEmpty(webhookSecret))
            {
                _logger.LogError("Stripe webhook secret not configured");
                return BadRequest("Webhook secret not configured");
            }

            Event stripeEvent;
            try
            {
                stripeEvent = EventUtility.ConstructEvent(json, stripeSignature, webhookSecret);
            }
            catch (StripeException e)
            {
                _logger.LogError(e, "ErrUS de signature Stripe webhook");
                return BadRequest("Invalid signature");
            }

            _logger.LogInformation("Événement Stripe reçu: {EventType} - {EventId}", stripeEvent.Type, stripeEvent.Id);

            // Traiter l'événement
            var processed = await _subscriptionService.ProcessStripeWebhookAsync(
                stripeEvent.Id, 
                stripeEvent.Type, 
                JsonSerializer.Deserialize<Dictionary<string, object>>(json) ?? new()
            );

            if (!processed)
            {
                _logger.LogWarning("Événement Stripe non traité: {EventType}", stripeEvent.Type);
            }

            // Gérer les événements spécifiques
            switch (stripeEvent.Type)
            {
                case "invoice.payment_succeeded":
                    await HandleInvoicePaymentSucceeded(stripeEvent);
                    break;
                
                case "invoice.payment_failed":
                    await HandleInvoicePaymentFailed(stripeEvent);
                    break;
                
                case "customer.subscription.updated":
                    await HandleSubscriptionUpdated(stripeEvent);
                    break;
                
                case "customer.subscription.deleted":
                    await HandleSubscriptionDeleted(stripeEvent);
                    break;
                
                case "customer.subscription.trial_will_end":
                    await HandleTrialWillEnd(stripeEvent);
                    break;
                
                default:
                    _logger.LogInformation("Événement Stripe non géré: {EventType}", stripeEvent.Type);
                    break;
            }

            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors du traitement du webhook Stripe");
            return StatusCode(500, "Webhook processing failed");
        }
    }

    // ===== Méthodes privées pour les webhooks =====

    private async Task HandleInvoicePaymentSucceeded(Event stripeEvent)
    {
        try
        {
            var invoice = (Invoice)stripeEvent.Data.Object;
            await _subscriptionService.HandleInvoicePaymentSucceededAsync(
                invoice.CustomerId, 
                invoice.Id, 
                invoice.AmountPaid / 100m
            );
            
            _logger.LogInformation("Paiement de facture réussi traité: {InvoiceId} - {CustomerId}", 
                invoice.Id, invoice.CustomerId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors du traitement de paiement réussi");
        }
    }

    private async Task HandleInvoicePaymentFailed(Event stripeEvent)
    {
        try
        {
            var invoice = (Invoice)stripeEvent.Data.Object;
            await _subscriptionService.HandleInvoicePaymentFailedAsync(
                invoice.CustomerId, 
                invoice.Id, 
                invoice.LastFinalizationError?.Message ?? "Payment failed"
            );
            
            _logger.LogInformation("Échec de paiement de facture traité: {InvoiceId} - {CustomerId}", 
                invoice.Id, invoice.CustomerId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement d'échec de paiement");
        }
    }

    private async Task HandleSubscriptionUpdated(Event stripeEvent)
    {
        try
        {
            var subscription = (Stripe.Subscription)stripeEvent.Data.Object;
            var changes = ExtractSubscriptionChanges(stripeEvent);
            
            await _subscriptionService.HandleSubscriptionUpdatedAsync(subscription.Id, changes);
            
            _logger.LogInformation("Mise à jour d'abonnement traitée: {SubscriptionId}", subscription.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement de mise à jour d'abonnement");
        }
    }

    private async Task HandleSubscriptionDeleted(Event stripeEvent)
    {
        try
        {
            var subscription = (Stripe.Subscription)stripeEvent.Data.Object;
            var cancellationReason = subscription.CancellationDetails?.Reason ?? "Unknown";
            
            await _subscriptionService.HandleSubscriptionDeletedAsync(subscription.Id, cancellationReason);
            
            _logger.LogInformation("Suppression d'abonnement traitée: {SubscriptionId}", subscription.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement de suppression d'abonnement");
        }
    }

    private async Task HandleTrialWillEnd(Event stripeEvent)
    {
        try
        {
            var subscription = (Stripe.Subscription)stripeEvent.Data.Object;
            await _subscriptionService.HandleTrialEndedAsync(subscription.CustomerId, subscription.Id);
            
            _logger.LogInformation("Fin d'essai traitée: {SubscriptionId} - {CustomerId}", 
                subscription.Id, subscription.CustomerId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement de fin d'essai");
        }
    }

    private static Dictionary<string, object> ExtractSubscriptionChanges(Event stripeEvent)
    {
        var changes = new Dictionary<string, object>();
        
        // Ici vous pourriez extraire les changements spécifiques depuis l'événement
        // En comparant les valeurs previous_attributes avec les valeurs actuelles
        
        return changes;
    }

    // ===== Méthodes utilitaires =====

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }
}

// ===== DTOs de requête =====

public record ReactivateSubscriptionRequest(string? Reason = null);
public record StartTrialRequest(Guid PlanId, int TrialDays = 14);
public record ExtendTrialRequest(int AdditionalDays, string? Reason = null);
public record ConvertTrialRequest(string PaymentMethodId);
public record AddPaymentMethodRequest(string PaymentMethodId);
public record ApplyPromoCodeRequest(string PromoCode);

public record FeatureAccessResponse
{
    public bool CanUse { get; init; }
    public required string FeatureName { get; init; }
    public int CurrentUsage { get; init; }
    public int Limit { get; init; }
    public double UsagePercentage { get; init; }
}
