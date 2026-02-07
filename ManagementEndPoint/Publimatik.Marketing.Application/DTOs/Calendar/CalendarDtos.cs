namespace Publimatik.Marketing.Application.DTOs.Calendar;

/// <summary>
/// DTO pour la vue calendrier avec événements
/// </summary>
public record CalendarViewDto(
    List<CalendarEventDto> Events,
    DateTime FromDate,
    DateTime ToDate,
    int TotalEvents = 0,
    Dictionary<string, int>? EventsByStatus = null
);

/// <summary>
/// DTO de réponse pour le calendrier par plage de dates - corrigé avec propriété Days
/// </summary>
public record CalendarRangeResponse(
    bool Success,
    CalendarViewDto? Calendar = null,
    List<CalendarDayDto>? Days = null, // Propriété manquante
    string? Message = null,
    List<string>? Errors = null
);

/// <summary>
/// DTO de réponse pour le calendrier simple
/// </summary>
public record CalendarResponse(
    bool Success,
    CalendarViewDto? Calendar = null,
    string? Message = null,
    List<string>? Errors = null
);

/// <summary>
/// DTO pour un jour du calendrier avec ses événements
/// </summary>
public record CalendarDayDto(
    DateTime Date,
    List<CalendarEventDto> Events,
    int EventCount = 0,
    bool HasEvents = false
);

/// <summary>
/// DTO pour un événement du calendrier
/// </summary>
public record CalendarEventDto(
    Guid Id,
    string Title,
    string Description,
    DateTime Date,
    string Status,
    string Color,
    string? Platform = null,
    string? MediaUrl = null
);

/// <summary>
/// DTO pour les statistiques du calendrier
/// </summary>
public record CalendarStatsDto(
    int TotalPosts,
    int PublishedPosts,
    int ScheduledPosts,
    int DraftPosts,
    int Year,
    int Month,
    Dictionary<string, int>? PostsByDay = null
);

/// <summary>
/// DTO pour synchroniser le calendrier externe - corrigé avec propriétés requises
/// </summary>
public record SyncCalendarRequest(
    string CalendarType, // "google", "outlook", "ics"
    string AccessToken,
    string CalendarProvider,
    string? ExternalCalendarId = null,
    bool ImportOnly = false,
    bool ExportOnly = false,
    Dictionary<string, object>? Settings = null
);

/// <summary>
/// DTO de réponse pour la synchronisation
/// </summary>
public record SyncCalendarResponse(
    bool Success,
    string? Message,
    int ImportedEvents = 0,
    int ExportedEvents = 0,
    List<string>? Errors = null
);

/// <summary>
/// DTO pour l'export de calendrier
/// </summary>
public record CalendarExportDto(
    string Format, // "ics", "json", "csv"
    string Content,
    string FileName,
    DateTime GeneratedAt
);