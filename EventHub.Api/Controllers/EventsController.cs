using EventHub.Application.DTOs;
using EventHub.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventHub.Api.Controllers;

[ApiController]
[Route("events")]
public sealed class EventsController(EventService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] EventQueryParameters query, CancellationToken ct) =>
        Ok(await service.GetPageAsync(query, ct));

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? title, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(title)) return BadRequest(new { error = "title is required" });
        return Ok((await service.SearchAsync(title, ct)).Items);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var item = await service.GetByIdAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<EventDetailDto>> Create(EventRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<EventDetailDto>> Update(int id, EventRequest request, CancellationToken ct)
    {
        var updated = await service.UpdateAsync(id, request, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await service.DeleteAsync(id, ct) ? NoContent() : NotFound();
}
