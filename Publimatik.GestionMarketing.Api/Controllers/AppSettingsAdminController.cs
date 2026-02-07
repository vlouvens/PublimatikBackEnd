using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Publimatik.Marketing.Application.DTOs.Common;
using Publimatik.Marketing.Application.DTOs.Settings;
using Publimatik.Marketing.Application.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace Publimatik.GestionMarketing.Api.Controllers;

[ApiController]
[Route("api/admin/app-settings")]
[Authorize(Roles = "SuperAdmin")]
public class AppSettingsAdminController : ControllerBase
{
    private readonly IAppSettingsService _service;
    private readonly ILogger<AppSettingsAdminController> _logger;
    public AppSettingsAdminController(IAppSettingsService service, ILogger<AppSettingsAdminController> logger)
    {
        _service = service; _logger = logger;
    }

    private Guid CurrentUserId
    {
        get
        {
            var val = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(val, out var g) ? g : Guid.Empty;
        }
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AppSettingDto>), 200)]
    public async Task<ActionResult<PagedResult<AppSettingDto>>> Search([FromQuery] string? search, [FromQuery] string? category, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
        => Ok(await _service.SearchAsync(search, category, page, pageSize, includeSensitive: true));

    [HttpGet("all")]
    [ProducesResponseType(typeof(IEnumerable<AppSettingDto>), 200)]
    public async Task<ActionResult<IEnumerable<AppSettingDto>>> GetAll([FromQuery] string? category)
        => Ok(await _service.GetAllAsync(category, includeSensitive: true));

    [HttpGet("{key}")]
    [ProducesResponseType(typeof(AppSettingDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<AppSettingDto>> Get([Required] string key)
    {
        var s = await _service.GetAsync(key, includeSensitive: true);
        if (s == null) return NotFound();
        return Ok(s);
    }

    [HttpPost]
    [ProducesResponseType(typeof(AppSettingDto), 201)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<AppSettingDto>> Create([FromBody] CreateAppSettingDto dto, [FromQuery] string? reason)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var created = await _service.CreateAsync(dto, CurrentUserId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers["User-Agent"], reason);
        return CreatedAtAction(nameof(Get), new { key = created.Key }, created);
    }

    [HttpPut("{key}")]
    [ProducesResponseType(typeof(AppSettingDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<AppSettingDto>> Update(string key, [FromBody] UpdateAppSettingDto dto, [FromQuery] string? reason)
    {
        var updated = await _service.UpdateAsync(key, dto, CurrentUserId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers["User-Agent"], reason);
        if (updated == null) return NotFound();
        return Ok(updated);
    }

    [HttpDelete("{key}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Delete(string key, [FromQuery] string? reason)
    {
        var ok = await _service.DeleteAsync(key, CurrentUserId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers["User-Agent"], reason);
        if (!ok) return NotFound();
        return NoContent();
    }

    [HttpPost("{key}/reset")]
    [ProducesResponseType(typeof(AppSettingDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<AppSettingDto>> Reset(string key, [FromQuery] string? reason)
    {
        var res = await _service.ResetAsync(key, CurrentUserId, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers["User-Agent"], reason);
        if (res == null) return NotFound();
        return Ok(res);
    }

    [HttpGet("{key}/history")]
    [ProducesResponseType(typeof(IEnumerable<SettingsAuditDto>), 200)]
    public async Task<ActionResult<IEnumerable<SettingsAuditDto>>> History(string key, [FromQuery] int take = 50)
        => Ok(await _service.GetHistoryAsync(key, take));

    [HttpPost("bulk-import")]
    [ProducesResponseType(typeof(object), 200)]
    public async Task<ActionResult<object>> BulkImport([FromBody] List<CreateAppSettingDto> dtos, [FromQuery] bool overwrite = false)
    {
        var count = await _service.BulkImportAsync(dtos, CurrentUserId, overwrite);
        return Ok(new { imported = count });
    }
}
