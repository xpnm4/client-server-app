using EventHub.Api.Contracts;
using EventHub.Api.Models;
using EventHub.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventHub.Api.Controllers;

[ApiController]
[Route("events")]
public sealed class EventsController(IEventStore store) : ControllerBase
{
    [HttpGet]
    public IActionResult GetAll() => Ok(store.GetAll());

    [HttpGet("search")]
    public IActionResult Search([FromQuery] string? title)
    {
        if (string.IsNullOrWhiteSpace(title)) return BadRequest(new { error = "title is required" });
        return Ok(store.Search(title));
    }

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var item = store.GetById(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public ActionResult<Event> Create(EventRequest request)
    {
        var created = store.Add(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public ActionResult<Event> Update(int id, EventRequest request)
    {
        var updated = store.Update(id, request);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id) => store.Delete(id) ? NoContent() : NotFound();
}
