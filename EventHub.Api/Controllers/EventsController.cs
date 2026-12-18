using System.ComponentModel.DataAnnotations;
using EventHub.Api.Configuration;
using EventHub.Application.DTOs;
using EventHub.Application.Services;
using EventHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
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
    /// <response code="401">Потрібен вхід (Bearer токен).</response>
    [Authorize(Policy = nameof(Authority.EventsCreate))]
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<EventDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<ActionResult<EventDetailDto>> Create(CreateEventRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, User.ToActor(), ct);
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
    [Authorize(Policy = "EventsUpdate")]
    [HttpPut("{id:int}")]
    [Consumes("application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<EventDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<ActionResult<EventDetailDto>> Update(int id, CreateEventRequest request, CancellationToken ct) =>
        Ok(await service.UpdateAsync(id, request, User.ToActor(), ct));

    /// <summary>Завантажує або замінює обкладинку події (JPEG чи PNG).</summary>
    /// <remarks>Файл передається в полі cover запиту multipart/form-data. Попередня обкладинка видаляється.</remarks>
    /// <param name="id">Ідентифікатор події.</param>
    /// <param name="cover">Файл зображення, до 5 МБ.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="200">Обкладинку збережено, у відповіді є coverImageUrl.</response>
    /// <response code="400">Файл порожній, завеликий або має непідтримуваний тип.</response>
    /// <response code="404">Подію не знайдено.</response>
    [Authorize(Policy = "EventsCover")]
    [HttpPost("{id:int}/cover")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<EventDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<EventDetailDto>> UploadCover(int id, IFormFile? cover, CancellationToken ct)
    {
        await using var content = cover?.OpenReadStream();
        var upload = cover is null ? null : new CoverImageUpload(content!, cover.FileName, cover.ContentType, cover.Length);
        return Ok(await service.UploadCoverAsync(id, upload, User.ToActor(), ct));
    }

    /// <summary>Повертає обкладинку події.</summary>
    /// <param name="id">Ідентифікатор події.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="200">Зображення з Content-Type image/jpeg або image/png.</response>
    /// <response code="404">Подію або обкладинку не знайдено.</response>
    [HttpGet("{id:int}/cover")]
    [Produces("image/jpeg", "image/png")]
    [ProducesResponseType<FileStreamResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> GetCover(int id, CancellationToken ct)
    {
        var cover = await service.GetCoverAsync(id, ct);
        return File(cover.Content, cover.ContentType, enableRangeProcessing: true);
    }

    /// <summary>Видаляє обкладинку події.</summary>
    /// <remarks>Якщо в події немає обкладинки, повертається 404.</remarks>
    /// <param name="id">Ідентифікатор події.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="204">Обкладинку видалено, coverImageUrl тепер null.</response>
    /// <response code="404">Подію не знайдено або в неї немає обкладинки.</response>
    [Authorize(Policy = "EventsCover")]
    [HttpDelete("{id:int}/cover")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> DeleteCover(int id, CancellationToken ct)
    {
        await service.DeleteCoverAsync(id, User.ToActor(), ct);
        return NoContent();
    }

    /// <summary>Видаляє подію разом із її реєстраціями.</summary>
    /// <param name="id">Ідентифікатор події.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="204">Подію видалено.</response>
    /// <response code="404">Подію не знайдено.</response>
    [Authorize(Policy = nameof(Authority.EventsDeleteAny))]
    [HttpDelete("{id:int}")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await service.DeleteAsync(id, User.ToActor(), ct);
        return NoContent();
    }

    /// <summary>Повертає прогноз погоди на день події (Open-Meteo).</summary>
    /// <param name="id">Ідентифікатор події.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="200">Прогноз на дату події.</response>
    /// <response code="404">Подію не знайдено, у неї немає координат або прогноз на цю дату ще недоступний.</response>
    /// <response code="503">Сервіс погоди тимчасово недоступний.</response>
    [HttpGet("{id:int}/weather")]
    [ProducesResponseType<WeatherForecastDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable, "application/problem+json")]
    public async Task<ActionResult<WeatherForecastDto>> GetWeather(int id, CancellationToken ct) =>
        Ok(await service.GetWeatherAsync(id, ct));
}
