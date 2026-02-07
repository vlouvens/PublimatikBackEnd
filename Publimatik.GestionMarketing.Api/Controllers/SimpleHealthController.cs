using Microsoft.AspNetCore.Mvc;

namespace Publimatik.GestionMarketing.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SimpleHealthController : ControllerBase
{
    [HttpGet]
    public ActionResult<object> Get()
    {
        return Ok(new
        {
            Status = "Healthy",
            Timestamp = DateTime.UtcNow,
            Version = "3.1.0-minimal",
            Message = "Publimatik API est fonctionnelle en mode minimal"
        });
    }

    [HttpGet("info")]
    public ActionResult<object> GetInfo()
    {
        return Ok(new
        {
            ApiName = "Publimatik Marketing API",
            Version = "3.1.0-minimal",
            Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development",
            Features = new[]
            {
                "Health Checks",
                "Swagger Documentation",
                "Basic API Infrastructure"
            },
            Documentation = "/swagger",
            Timestamp = DateTime.UtcNow
        });
    }
}
