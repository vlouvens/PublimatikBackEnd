using Publimatik.Marketing.Application.DTOs.Calendar;

namespace Publimatik.Marketing.Application.Interfaces;

/// <summary>
/// Interface pour la gestion du calendrier marketing
/// </summary>
public interface ICalendarService
{
    /// <summary>
    /// Récupère les événements du calendrier pour une plage de dates
    /// </summary>
    Task<CalendarRangeResponse> GetCalendarAsync(Guid userId, DateTime startDate, DateTime endDate);

    /// <summary>
    /// Récupère les événements du calendrier pour une date spécifique
    /// </summary>
    Task<CalendarResponse> GetCalendarByDateAsync(Guid userId, DateTime date);

    /// <summary>
    /// Synchronise le calendrier avec un service externe
    /// </summary>
    Task<bool> SyncCalendarAsync(Guid userId, SyncCalendarRequest request);

    /// <summary>
    /// Récupère la vue calendrier complète (méthode alternative)
    /// </summary>
    Task<CalendarViewDto> GetCalendarViewAsync(Guid userId, DateTime fromDate, DateTime toDate);

    /// <summary>
    /// Récupère les statistiques du calendrier
    /// </summary>
    Task<CalendarStatsDto> GetCalendarStatsAsync(Guid userId, int year, int month);

    /// <summary>
    /// Exporte le calendrier dans différents formats
    /// </summary>
    Task<string> ExportCalendarAsync(Guid userId, DateTime fromDate, DateTime toDate, string format = "ics");
}