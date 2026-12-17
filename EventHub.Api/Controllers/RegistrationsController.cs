using EventHub.Application.DTOs;
using EventHub.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventHub.Api.Controllers;

[ApiController]
[Route("events/{eventId:int}/registrations")]
public sealed class RegistrationsController(RegistrationService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RegistrationDto>>> GetAll(int eventId, CancellationToken ct) =>
        Ok(await service.GetByEventAsync(eventId, ct));

    [HttpPost]
    public async Task<ActionResult<RegistrationDto>> Create(int eventId, CreateRegistrationRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(eventId, request, ct);
        return Created($"/events/{eventId}/registrations", created);
    }
}
