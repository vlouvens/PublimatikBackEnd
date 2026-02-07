using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.Marketing.Application.DTOs.Calendar;
using Publimatik.Marketing.Application.Interfaces;
using System.Security.Claims;
using System.Text;

namespace Publimatik.GestionMarketing.Api.Controllers;

[ApiController]
[Route("api/calendar")]
[Authorize]
public class CalendarController : ControllerBase
{
    private readonly ICalendarService _calendar;
    private readonly ILogger<CalendarController> _log;

    public CalendarController(ICalendarService calendarService, ILogger<CalendarController> logger)
    {
        _calendar = calendarService;
        _log = logger;
    }

    private Guid GetUserId()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdValue == null)
        {
            _log.LogWarning("Aucun identifiant utilisatUS trouvé dans le token.");
            throw new UnauthorizedAccessException("UtilisatUS non authentifié.");
        }
        return Guid.Parse(userIdValue);
    }

    /// <summary>
    /// Récupérer les posts par date
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<CalendarRangeResponse>> GetCalendar(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate)
    {
        var userId = GetUserId();
        var result = await _calendar.GetCalendarAsync(userId, startDate, endDate).ConfigureAwait(false);
        return Ok(result);
    }

    /// <summary>
    /// Récupérer les posts pour une date spécifique
    /// </summary>
    [HttpGet("date")]
    public async Task<ActionResult<CalendarResponse>> GetCalendarByDate([FromQuery] DateTime date)
    {
        var userId = GetUserId();
        var result = await _calendar.GetCalendarByDateAsync(userId, date).ConfigureAwait(false);
        return Ok(result);
    }

    /// <summary>
    /// Synchronisation avec des calendriers externes (fictif)
    /// </summary>
    [HttpPost("sync")]
    public async Task<ActionResult> SyncCalendar([FromBody] SyncCalendarRequest request)
    {
        var userId = GetUserId();
        var result = await _calendar.SyncCalendarAsync(userId, request).ConfigureAwait(false);

        if (!result)
        {
            return BadRequest(new { message = "Échec de la synchronisation du calendrier" });
        }

        _log.LogInformation("Calendrier synchronisé pour l'utilisatUS: {UserId}", userId);

        return Ok(new { message = "Synchronisation réussie" });
    }

    /// <summary>
    /// Exporter les posts en format .ICS pour Outlook/Google Calendar
    /// </summary>
    [HttpGet("export")]
    public async Task<ActionResult> ExportCalendar(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        var userId = GetUserId();
        var fromDate = startDate.GetValueOrDefault(DateTime.Now.Date);
        var toDate = endDate.GetValueOrDefault(DateTime.Now.Date.AddMonths(1));
        var icsContent = await _calendar.ExportCalendarAsync(userId, fromDate, toDate, "ics").ConfigureAwait(false);

        var fileName = $"publimatik-calendar-{fromDate:yyyyMM}.ics";
        _log.LogInformation("Calendrier exporté pour l'utilisatUS: {UserId}", userId);

        return File(Encoding.UTF8.GetBytes(icsContent), "text/calendar", fileName);
    }
}
