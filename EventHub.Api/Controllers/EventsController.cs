using System.ComponentModel.DataAnnotations;
using EventHub.Application.DTOs;
using EventHub.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventHub.Api.Controllers;

[ApiController]
[Route("events")]
public sealed class EventsController(EventService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<EventDto>>> GetAll([FromQuery] EventQueryParameters query, CancellationToken ct) =>
        Ok(await service.GetPageAsync(query, ct));

    [HttpGet("search")]
    public async Task<ActionResult<IReadOnlyList<EventDto>>> Search([FromQuery, Required, MaxLength(100)] string title, CancellationToken ct) =>
        Ok((await service.SearchAsync(title, ct)).Items);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EventDetailDto>> GetById(int id, CancellationToken ct) =>
        Ok(await service.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<EventDetailDto>> Create(CreateEventRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<EventDetailDto>> Update(int id, CreateEventRequest request, CancellationToken ct) =>
        Ok(await service.UpdateAsync(id, request, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
