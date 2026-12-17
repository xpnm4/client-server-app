using Microsoft.AspNetCore.Mvc;

namespace EventHub.Api.Controllers;

/// <summary>Перевірка стану застосунку.</summary>
[ApiController]
[Route("health")]
public sealed class HealthController : ControllerBase
{
    /// <summary>Повертає статус і поточний час UTC.</summary>
    /// <response code="200">Застосунок працює.</response>
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new { status = "ok", timestamp = DateTimeOffset.UtcNow });
    }
}
