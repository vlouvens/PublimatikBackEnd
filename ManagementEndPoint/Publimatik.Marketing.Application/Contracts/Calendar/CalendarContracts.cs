using MediatR;
using Publimatik.Marketing.Application.DTOs.Calendar;

namespace Publimatik.Marketing.Application.Contracts.Calendar.Queries;

/// <summary>
/// Requte pour obtenir le calendrier pour une plage de dates
/// </summary>
public record GetCalendarQuery(Guid UserId, DateTime StartDate, DateTime EndDate) : IRequest<CalendarRangeResponse>;

/// <summary>
/// Requte pour obtenir le calendrier pour une date spcifique
/// </summary>
public record GetCalendarByDateQuery(Guid UserId, DateTime Date) : IRequest<CalendarResponse>;

/// <summary>
/// Requte pour exporter le calendrier au format ICS
/// </summary>
public record ExportCalendarQuery(Guid UserId, DateTime? StartDate, DateTime? EndDate) : IRequest<string>;

/// <summary>
/// Commande pour synchroniser le calendrier avec un fournissUS externe
/// </summary>
public record SyncCalendarCommand(Guid UserId, string Provider, string AccessToken) : IRequest<bool>;