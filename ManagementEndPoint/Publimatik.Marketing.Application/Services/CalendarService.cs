using Microsoft.Extensions.Logging;
using Publimatik.Marketing.Application.DTOs.Calendar;
using Publimatik.Marketing.Application.Interfaces;
using Publimatik.Marketing.Domain.Repositories.Interfaces;

namespace Publimatik.Marketing.Application.Services;

/// <summary>
/// Service de gestion du calendrier - Application Layer
/// </summary>
public class CalendarService : ICalendarService
{
    private readonly IPostRepository _postRepository;
    private readonly ILogger<CalendarService> _logger;

    public CalendarService(IPostRepository postRepository, ILogger<CalendarService> logger)
    {
        _postRepository = postRepository;
        _logger = logger;
    }

    public async Task<CalendarRangeResponse> GetCalendarAsync(Guid userId, DateTime startDate, DateTime endDate)
    {
        try
        {
            var calendarView = await GetCalendarViewAsync(userId, startDate, endDate);
            return new CalendarRangeResponse(
                Success: true,
                Calendar: calendarView
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du calendrier pour l'utilisateur {UserId}", userId);
            return new CalendarRangeResponse(
                Success: false,
                Message: "ErrUS lors de la récupération du calendrier",
                Errors: new List<string> { ex.Message }
            );
        }
    }

    public async Task<CalendarResponse> GetCalendarByDateAsync(Guid userId, DateTime date)
    {
        try
        {
            var startDate = date.Date;
            var endDate = startDate.AddDays(1);
            var calendarView = await GetCalendarViewAsync(userId, startDate, endDate);

            return new CalendarResponse(
                Success: true,
                Calendar: calendarView
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors de la récupération du calendrier pour la date {Date}", date);
            return new CalendarResponse(
                Success: false,
                Message: "ErrUS lors de la récupération du calendrier",
                Errors: new List<string> { ex.Message }
            );
        }
    }

    public async Task<bool> SyncCalendarAsync(Guid userId, SyncCalendarRequest request)
    {
        try
        {
            _logger.LogInformation("Synchronisation calendrier {CalendarType} pour l'utilisateur {UserId}", 
                request.CalendarType, userId);

            // Implémentation basique - à étendre selon les besoins
            await Task.Delay(100); // Simulation
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la synchronisation du calendrier pour l'utilisateur {UserId}", userId);
            return false;
        }
    }

    public async Task<CalendarViewDto> GetCalendarViewAsync(Guid userId, DateTime fromDate, DateTime toDate)
    {
        try
        {
            _logger.LogDebug("Récupération du calendrier pour l'utilisatUS {UserId} du {FromDate} au {ToDate}",
                userId, fromDate, toDate);

            // Récupérer tous les posts de l'utilisatUS dans la période
            var posts = await _postRepository.GetPostsByDateRangeAsync(userId, fromDate, toDate);

            var calendarEvents = posts.Select(post => new CalendarEventDto(
                post.Id,
                post.Title,
                post.Content.Length > 100 ? post.Content[..100] + "..." : post.Content,
                post.ScheduledFor ?? post.CreatedAt,
                post.Status,
                GetEventColor(post.Status)
            )).ToList();

            return new CalendarViewDto(calendarEvents, fromDate, toDate);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de la récupération du calendrier pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    public async Task<CalendarStatsDto> GetCalendarStatsAsync(Guid userId, int year, int month)
    {
        try
        {
            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            var posts = await _postRepository.GetPostsByDateRangeAsync(userId, startDate, endDate);

            var totalPosts = posts.Count();
            var publishedPosts = posts.Count(p => p.Status == "Published");
            var scheduledPosts = posts.Count(p => p.Status == "Scheduled");
            var draftPosts = posts.Count(p => p.Status == "Draft");

            return new CalendarStatsDto(
                totalPosts,
                publishedPosts,
                scheduledPosts,
                draftPosts,
                year,
                month
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ErrUS lors du calcul des statistiques du calendrier pour l'utilisatUS {UserId}", userId);
            throw;
        }
    }

    public async Task<string> ExportCalendarAsync(Guid userId, DateTime fromDate, DateTime toDate, string format = "ics")
    {
        try
        {
            var posts = await _postRepository.GetPostsByDateRangeAsync(userId, fromDate, toDate);

            if (format.ToLower() == "ics")
            {
                return GenerateIcsCalendar(posts, userId);
            }
            else if (format.ToLower() == "json")
            {
                return System.Text.Json.JsonSerializer.Serialize(posts.Select(p => new
                {
                    p.Id,
                    p.Title,
                    p.Content,
                    ScheduledFor = p.ScheduledFor ?? p.CreatedAt,
                    p.Status
                }));
            }

            throw new ArgumentException($"Format {format} non supporté");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors de l'export du calendrier pour l'utilisateur {UserId}", userId);
            throw;
        }
    }

    private static string GetEventColor(string status)
    {
        return status switch
        {
            "Published" => "#28a745", // Vert
            "Scheduled" => "#007bff", // Bleu
            "Draft" => "#6c757d",     // Gris
            "Failed" => "#dc3545",    // Rouge
            _ => "#17a2b8"           // Cyan par défaut
        };
    }

    private static string GenerateIcsCalendar(IEnumerable<Domain.Entities.Post> posts, Guid userId)
    {
        var ics = new System.Text.StringBuilder();
        ics.AppendLine("BEGIN:VCALENDAR");
        ics.AppendLine("VERSION:2.0");
        ics.AppendLine("PRODID:-//Publimatik//Calendar//EN");
        ics.AppendLine("CALSCALE:GREGORIAN");

        foreach (var post in posts)
        {
            var eventDate = post.ScheduledFor ?? post.CreatedAt;
            
            ics.AppendLine("BEGIN:VEVENT");
            ics.AppendLine($"UID:{post.Id}@publimatik.com");
            ics.AppendLine($"DTSTART:{eventDate:yyyyMMddTHHmmssZ}");
            ics.AppendLine($"DTEND:{eventDate.AddHours(1):yyyyMMddTHHmmssZ}");
            ics.AppendLine($"SUMMARY:{post.Title}");
            ics.AppendLine($"DESCRIPTION:{post.Content.Replace("\n", "\\n")}");
            ics.AppendLine($"STATUS:{post.Status.ToUpper()}");
            ics.AppendLine("END:VEVENT");
        }

        ics.AppendLine("END:VCALENDAR");
        return ics.ToString();
    }
}