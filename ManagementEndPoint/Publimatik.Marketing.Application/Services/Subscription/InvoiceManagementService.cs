using Microsoft.Extensions.Logging;
using Stripe;
using Publimatik.Marketing.Application.DTOs.Subscriptions;
using Publimatik.Marketing.Application.Services.Subscription.Interfaces;
using Publimatik.Marketing.Domain.Repositories.Interfaces;

namespace Publimatik.Marketing.Application.Services.Subscription;

/// <summary>
/// Service de gestion des factures (SRP)
/// </summary>
public class InvoiceManagementService : IInvoiceManagementService
{
    private readonly InvoiceService _stripeInvoiceService;
    private readonly IUserRepository _userRepository;
    private readonly ILogger<InvoiceManagementService> _logger;

    public InvoiceManagementService(
        InvoiceService stripeInvoiceService,
        IUserRepository userRepository,
        ILogger<InvoiceManagementService> logger)
    {
        _stripeInvoiceService = stripeInvoiceService ?? throw new ArgumentNullException(nameof(stripeInvoiceService));
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<List<InvoiceDto>> GetInvoicesAsync(Guid userId, int limit = 20, string? status = null)
    {
        try
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user?.StripeCustomerId == null)
            {
                _logger.LogWarning("Aucun client Stripe trouvé pour l'utilisateur {UserId}", userId);
                return new List<InvoiceDto>();
            }

            var options = new InvoiceListOptions
            {
                Customer = user.StripeCustomerId,
                Limit = limit
            };

            if (!string.IsNullOrEmpty(status))
                options.Status = status;

            var invoices = await _stripeInvoiceService.ListAsync(options);

            return invoices.Data.Select(invoice => new InvoiceDto
            {
                Id = invoice.Id,
                Status = invoice.Status,
                Amount = invoice.AmountPaid / 100m, // Convertir de centimes
                Currency = invoice.Currency,
                CreatedAt = invoice.Created,
                DueDate = invoice.DueDate,
                PaidAt = invoice.StatusTransitions?.PaidAt,
                InvoiceUrl = invoice.HostedInvoiceUrl,
                InvoicePdf = invoice.InvoicePdf
            }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des factures pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<InvoiceDto?> GetInvoiceAsync(Guid userId, string invoiceId)
    {
        try
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user?.StripeCustomerId == null)
                return null;

            var invoice = await _stripeInvoiceService.GetAsync(invoiceId);
            
            // Vérifier que la facture appartient bien au client
            if (invoice.CustomerId != user.StripeCustomerId)
            {
                _logger.LogWarning("Tentative d'accès à une facture non autorisée {InvoiceId} par l'utilisateur {UserId}",
                    invoiceId, userId);
                return null;
            }

            return new InvoiceDto
            {
                Id = invoice.Id,
                Status = invoice.Status,
                Amount = invoice.AmountPaid / 100m,
                Currency = invoice.Currency,
                CreatedAt = invoice.Created,
                DueDate = invoice.DueDate,
                PaidAt = invoice.StatusTransitions?.PaidAt,
                InvoiceUrl = invoice.HostedInvoiceUrl,
                InvoicePdf = invoice.InvoicePdf
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération de la facture {InvoiceId} pour l'utilisateur {UserId}",
                invoiceId, userId);
            throw;
        }
    }

    public async Task<string?> GetInvoicePdfAsync(Guid userId, string invoiceId)
    {
        try
        {
            var invoice = await GetInvoiceAsync(userId, invoiceId);
            return invoice?.InvoicePdf;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du PDF de la facture {InvoiceId} pour l'utilisateur {UserId}",
                invoiceId, userId);
            throw;
        }
    }

    public async Task<InvoiceOperationResponse> PayInvoiceAsync(Guid userId, string invoiceId)
    {
        try
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user?.StripeCustomerId == null)
                return new InvoiceOperationResponse(false, "Client Stripe non trouvé");

            var invoice = await _stripeInvoiceService.GetAsync(invoiceId);
            
            if (invoice.CustomerId != user.StripeCustomerId)
                return new InvoiceOperationResponse(false, "Facture non autorisée");

            if (invoice.Status == "paid")
                return new InvoiceOperationResponse(true, "Facture déjà payée");

            var paidInvoice = await _stripeInvoiceService.PayAsync(invoiceId);

            _logger.LogInformation("Facture {InvoiceId} payée pour l'utilisateur {UserId}",
                invoiceId, userId);

            return new InvoiceOperationResponse(true, "Facture payée avec succès");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du paiement de la facture {InvoiceId} pour l'utilisateur {UserId}",
                invoiceId, userId);
            return new InvoiceOperationResponse(false, $"Erreur lors du paiement: {ex.Message}");
        }
    }

    public async Task<InvoiceOperationResponse> VoidInvoiceAsync(Guid userId, string invoiceId)
    {
        try
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user?.StripeCustomerId == null)
                return new InvoiceOperationResponse(false, "Client Stripe non trouvé");

            var invoice = await _stripeInvoiceService.GetAsync(invoiceId);
            
            if (invoice.CustomerId != user.StripeCustomerId)
                return new InvoiceOperationResponse(false, "Facture non autorisée");

            if (invoice.Status == "void")
                return new InvoiceOperationResponse(true, "Facture déjà annulée");

            var voidedInvoice = await _stripeInvoiceService.VoidInvoiceAsync(invoiceId);

            _logger.LogInformation("Facture {InvoiceId} annulée pour l'utilisateur {UserId}",
                invoiceId, userId);

            return new InvoiceOperationResponse(true, "Facture annulée avec succès");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'annulation de la facture {InvoiceId} pour l'utilisateur {UserId}",
                invoiceId, userId);
            return new InvoiceOperationResponse(false, $"Erreur lors de l'annulation: {ex.Message}");
        }
    }

    public async Task<InvoiceStatsDto> GetInvoiceStatsAsync(Guid userId)
    {
        try
        {
            var invoices = await GetInvoicesAsync(userId, 100);

            var stats = new InvoiceStatsDto
            {
                TotalInvoices = invoices.Count,
                PaidInvoices = invoices.Count(i => i.Status == "paid"),
                UnpaidInvoices = invoices.Count(i => i.Status == "open"),
                VoidInvoices = invoices.Count(i => i.Status == "void"),
                TotalAmountPaid = invoices.Where(i => i.Status == "paid").Sum(i => i.Amount),
                TotalAmountDue = invoices.Where(i => i.Status == "open").Sum(i => i.Amount),
                Currency = invoices.FirstOrDefault()?.Currency ?? "EUR",
                LastInvoiceDate = invoices.Max(i => i.CreatedAt),
                NextDueDate = invoices.Where(i => i.Status == "open" && i.DueDate.HasValue)
                                    .Min(i => i.DueDate)
            };

            return stats;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du calcul des statistiques de factures pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<List<InvoiceDto>> GetOverdueInvoicesAsync(Guid userId)
    {
        try
        {
            var allInvoices = await GetInvoicesAsync(userId, 100, "open");
            var now = DateTime.UtcNow;

            return allInvoices.Where(invoice => 
                invoice.DueDate.HasValue && 
                invoice.DueDate.Value < now
            ).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération des factures en retard pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public Task<List<InvoiceDto>> GetInvoicesAsync(Guid userId, int limit = 10)
    {
        throw new NotImplementedException();
    }

    public Task<InvoiceDto?> GetInvoiceAsync(string invoiceId)
    {
        throw new NotImplementedException();
    }

    public Task<byte[]?> GetInvoicePdfAsync(string invoiceId)
    {
        throw new NotImplementedException();
    }

    public Task<bool> RetryInvoicePaymentAsync(string invoiceId)
    {
        throw new NotImplementedException();
    }
}
