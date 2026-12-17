using EventHub.Application.DTOs;
using EventHub.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventHub.Api.Controllers;

[ApiController]
[Route("events/{eventId:int}/registrations")]
public sealed class RegistrationsController(RegistrationService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(int eventId, CancellationToken ct)
    {
        var list = await service.GetByEventAsync(eventId, ct);
        return list is null ? NotFound() : Ok(list);
    }

    [HttpPost]
    public async Task<ActionResult<RegistrationDto>> Create(int eventId, CreateRegistrationRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(eventId, request, ct);
        if (created is null) return NotFound();
        return Created($"/events/{eventId}/registrations", created);
    }
}
