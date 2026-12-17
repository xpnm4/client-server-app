using System.ComponentModel.DataAnnotations;
using EventHub.Application.DTOs;
using EventHub.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventHub.Api.Controllers;

/// <summary>Події.</summary>
[ApiController]
[Route("events")]
[Produces("application/json")]
public sealed class EventsController(EventService service) : ControllerBase
{
    /// <summary>Повертає сторінку подій з фільтрами та сортуванням.</summary>
    /// <param name="query">Параметри пагінації, фільтрів і сортування.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="200">Сторінка подій.</response>
    /// <response code="400">Неправильні параметри, наприклад DateFrom пізніше за DateTo.</response>
    [HttpGet]
    [ProducesResponseType<PagedResult<EventDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PagedResult<EventDto>>> GetAll([FromQuery] EventQueryParameters query, CancellationToken ct) =>
        Ok(await service.GetPageAsync(query, ct));

    /// <summary>Шукає події за назвою без урахування регістру.</summary>
    /// <param name="title">Частина назви.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="200">Знайдені події (може бути порожній масив).</response>
    /// <response code="400">Параметр title порожній.</response>
    [HttpGet("search")]
    [ProducesResponseType<IReadOnlyList<EventDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<EventDto>>> Search([FromQuery, Required, MaxLength(100)] string title, CancellationToken ct) =>
        Ok((await service.SearchAsync(title, ct)).Items);

    /// <summary>Повертає подію разом із реєстраціями.</summary>
    /// <param name="id">Ідентифікатор події.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="200">Подію знайдено.</response>
    /// <response code="404">Подію не знайдено.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<EventDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<EventDetailDto>> GetById(int id, CancellationToken ct) =>
        Ok(await service.GetByIdAsync(id, ct));

    /// <summary>Створює подію.</summary>
    /// <param name="request">Дані нової події.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="201">Подію створено, заголовок Location містить її адресу.</response>
    /// <response code="400">Неправильні дані запиту.</response>
    /// <response code="422">Категорії не існує.</response>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<EventDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<ActionResult<EventDetailDto>> Create(CreateEventRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Повністю оновлює подію.</summary>
    /// <param name="id">Ідентифікатор події.</param>
    /// <param name="request">Нові дані події.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="200">Подію оновлено.</response>
    /// <response code="400">Неправильні дані запиту.</response>
    /// <response code="404">Подію не знайдено.</response>
    /// <response code="422">Категорії не існує.</response>
    [HttpPut("{id:int}")]
    [Consumes("application/json")]
    [ProducesResponseType<EventDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<ActionResult<EventDetailDto>> Update(int id, CreateEventRequest request, CancellationToken ct) =>
        Ok(await service.UpdateAsync(id, request, ct));

    /// <summary>Видаляє подію разом із її реєстраціями.</summary>
    /// <param name="id">Ідентифікатор події.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="204">Подію видалено.</response>
    /// <response code="404">Подію не знайдено.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
