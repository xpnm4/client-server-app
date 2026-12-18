using EventHub.Application.DTOs;
using EventHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHub.Api.Controllers;

/// <summary>Реєстрації відвідувачів на конкретну подію.</summary>
[ApiController]
[Route("events/{eventId:int}/registrations")]
[Produces("application/json")]
public sealed class RegistrationsController(RegistrationService service) : ControllerBase
{
    /// <summary>Повертає всі реєстрації події, від новіших до старіших.</summary>
    /// <param name="eventId">Ідентифікатор події.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="200">Список реєстрацій (може бути порожнім).</response>
    /// <response code="404">Подію не знайдено.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RegistrationDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<RegistrationDto>>> GetAll(int eventId, CancellationToken ct) =>
        Ok(await service.GetByEventAsync(eventId, ct));

    /// <summary>Повертає одну реєстрацію події.</summary>
    /// <param name="eventId">Ідентифікатор події.</param>
    /// <param name="id">Ідентифікатор реєстрації.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="200">Реєстрацію знайдено.</response>
    /// <response code="404">Реєстрацію для цієї події не знайдено.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<RegistrationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<RegistrationDto>> GetById(int eventId, int id, CancellationToken ct) =>
        Ok(await service.GetByIdAsync(eventId, id, ct));

    /// <summary>Реєструє відвідувача на подію.</summary>
    /// <remarks>Email нормалізується (trim, нижній регістр). Нова реєстрація має стан pending.</remarks>
    /// <param name="eventId">Ідентифікатор події.</param>
    /// <param name="request">Ім'я та email відвідувача.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="201">Реєстрацію створено, підтвердження поставлено в чергу (jobId).</response>
    /// <response code="400">Неправильні дані запиту.</response>
    /// <response code="404">Подію не знайдено.</response>
    /// <response code="409">Цей email уже зареєстровано на подію.</response>
    /// <response code="422">Місць немає або подія вже почалася.</response>
    /// <response code="401">Потрібен вхід (Bearer токен).</response>
    [Authorize]
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<CreateRegistrationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<ActionResult<CreateRegistrationResponse>> Create(int eventId, CreateRegistrationRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(eventId, request, ct);
        return Created($"/events/{eventId}/registrations", created);
    }

    /// <summary>Оновлює ім'я відвідувача та стан реєстрації.</summary>
    /// <param name="eventId">Ідентифікатор події.</param>
    /// <param name="id">Ідентифікатор реєстрації.</param>
    /// <param name="request">Нові дані реєстрації.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="200">Реєстрацію оновлено.</response>
    /// <response code="400">Неправильні дані запиту.</response>
    /// <response code="404">Реєстрацію для цієї події не знайдено.</response>
    [HttpPut("{id:int}")]
    [Consumes("application/json")]
    [ProducesResponseType<RegistrationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<RegistrationDto>> Update(int eventId, int id, UpdateRegistrationRequest request, CancellationToken ct) =>
        Ok(await service.UpdateAsync(eventId, id, request, ct));

    /// <summary>Видаляє реєстрацію.</summary>
    /// <param name="eventId">Ідентифікатор події.</param>
    /// <param name="id">Ідентифікатор реєстрації.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="204">Реєстрацію видалено.</response>
    /// <response code="404">Реєстрацію для цієї події не знайдено.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(int eventId, int id, CancellationToken ct)
    {
        await service.DeleteAsync(eventId, id, ct);
        return NoContent();
    }
}
