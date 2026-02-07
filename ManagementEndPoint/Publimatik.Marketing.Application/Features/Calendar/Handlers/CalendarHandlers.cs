using MediatR;
using Publimatik.Marketing.Application.Contracts.Calendar.Queries;
using Publimatik.Marketing.Application.DTOs.Calendar;
using Publimatik.Marketing.Application.Interfaces;
using System.Text;

namespace Publimatik.Marketing.Application.Features.Calendar.Handlers;

/// <summary>
/// Handler pour la requête GetCalendarQuery
/// </summary>
public class GetCalendarQueryHandler : IRequestHandler<GetCalendarQuery, CalendarRangeResponse>
{
    private readonly ICalendarService _calendarService;

    public GetCalendarQueryHandler(ICalendarService calendarService)
    {
        _calendarService = calendarService;
    }

    public async Task<CalendarRangeResponse> Handle(GetCalendarQuery request, CancellationToken cancellationToken)
    {
        return await _calendarService.GetCalendarAsync(request.UserId, request.StartDate, request.EndDate);
    }
}

/// <summary>
/// Handler pour la requête GetCalendarByDateQuery
/// </summary>
public class GetCalendarByDateQueryHandler : IRequestHandler<GetCalendarByDateQuery, CalendarResponse>
{
    private readonly ICalendarService _calendarService;

    public GetCalendarByDateQueryHandler(ICalendarService calendarService)
    {
        _calendarService = calendarService;
    }

    public async Task<CalendarResponse> Handle(GetCalendarByDateQuery request, CancellationToken cancellationToken)
    {
        return await _calendarService.GetCalendarByDateAsync(request.UserId, request.Date);
    }
}

/// <summary>
/// Handler pour la commande SyncCalendarCommand
/// </summary>
public class SyncCalendarCommandHandler : IRequestHandler<SyncCalendarCommand, bool>
{
    private readonly ICalendarService _calendarService;

    public SyncCalendarCommandHandler(ICalendarService calendarService)
    {
        _calendarService = calendarService;
    }

    public Task<bool> Handle(SyncCalendarCommand request, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    //public async Task<bool> Handle(SyncCalendarCommand request, CancellationToken cancellationToken)
    //{
    //    SyncCalendarRequest syncRequest = new SyncCalendarRequest { CalendarProvider = request.Provider, AccessToken = request.AccessToken };
    //    return await _calendarService.SyncCalendarAsync(request.UserId, syncRequest);
    //}
}

/// <summary>
/// Handler pour la requête ExportCalendarQuery
/// </summary>
public class ExportCalendarQueryHandler : IRequestHandler<ExportCalendarQuery, string>
{
    private readonly ICalendarService _calendarService;

    public ExportCalendarQueryHandler(ICalendarService calendarService)
    {
        _calendarService = calendarService;
    }

    public async Task<string> Handle(ExportCalendarQuery request, CancellationToken cancellationToken)
    {
        var start = request.StartDate ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        var end = request.EndDate ?? start.AddMonths(1).AddDays(-1);

        var calendar = await _calendarService.GetCalendarAsync(request.UserId, start, end);
        return GenerateIcsContent(calendar);
    }

    private string GenerateIcsContent(CalendarRangeResponse calendar)
    {
        var ics = new StringBuilder();

        // ICS Header
        ics.AppendLine("BEGIN:VCALENDAR");
        ics.AppendLine("VERSION:2.0");
        ics.AppendLine("PRODID:-//Publimatik//Marketing Calendar//FR");
        ics.AppendLine("CALSCALE:GREGORIAN");
        ics.AppendLine("METHOD:PUBLISH");
        ics.AppendLine("X-WR-CALNAME:Publimatik - Calendrier Marketing");
        ics.AppendLine("X-WR-CALDESC:Calendrier de planification des contenus marketing");

        // Events
        if (calendar?.Days != null)
        {
            foreach (var day in calendar.Days)
            {
                if (day?.Events == null) continue; // Correction: utiliser Events au lieu de Posts
                foreach (var evt in day.Events)
                {
                    ics.AppendLine("BEGIN:VEVENT");
                    ics.AppendLine($"UID:{evt.Id}@publimatik.com");
                    ics.AppendLine($"DTSTAMP:{DateTime.UtcNow:yyyyMMddTHHmmssZ}");
                    ics.AppendLine($"DTSTART:{evt.Date:yyyyMMddTHHmmssZ}");
                    ics.AppendLine($"DTEND:{evt.Date.AddHours(1):yyyyMMddTHHmmssZ}");
                    ics.AppendLine($"SUMMARY:{EscapeIcsText(evt.Title)}");
                    ics.AppendLine($"DESCRIPTION:{EscapeIcsText(evt.Description)} - Plateforme: {evt.Platform} - Statut: {evt.Status}");
                    ics.AppendLine($"STATUS:{GetIcsStatus(evt.Status)}");
                    ics.AppendLine("CATEGORIES:Marketing,Social Media");
                    ics.AppendLine("END:VEVENT");
                }
            }
        }

        // ICS Footer
        ics.AppendLine("END:VCALENDAR");

        return ics.ToString();
    }

    private string EscapeIcsText(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        return text
            .Replace("\\", "\\\\")
            .Replace(",", "\\,")
            .Replace(";", "\\;")
            .Replace("\n", "\\n")
            .Replace("\r", "");
    }

    private string GetIcsStatus(string status)
    {
        return status?.ToLower() switch
        {
            "published" => "CONFIRMED",
            "scheduled" => "TENTATIVE",
            "draft" => "TENTATIVE",
            _ => "TENTATIVE"
        };
    }
}