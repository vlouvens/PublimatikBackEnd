using Publimatik.Marketing.Application.DTOs.Subscriptions;

namespace Publimatik.Marketing.Application.Services.Subscription.Interfaces;

/// <summary>
/// Interface pour la gestion des factures
/// </summary>
public interface IInvoiceManagementService
{
    // Consultation des factures
    Task<List<InvoiceDto>> GetInvoicesAsync(Guid userId, int limit = 20, string? status = null);
    Task<InvoiceDto?> GetInvoiceAsync(Guid userId, string invoiceId);
    Task<string?> GetInvoicePdfAsync(Guid userId, string invoiceId);
    Task<List<InvoiceDto>> GetOverdueInvoicesAsync(Guid userId);
    Task<InvoiceStatsDto> GetInvoiceStatsAsync(Guid userId);
    
    // Actions sur les factures
    Task<InvoiceOperationResponse> PayInvoiceAsync(Guid userId, string invoiceId);
    Task<InvoiceOperationResponse> VoidInvoiceAsync(Guid userId, string invoiceId);
    Task<bool> RetryInvoicePaymentAsync(string invoiceId);
}
