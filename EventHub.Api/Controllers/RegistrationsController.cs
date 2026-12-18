using EventHub.Api.Configuration;
using EventHub.Application.DTOs;
using EventHub.Application.Services;
using EventHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHub.Api.Controllers;

/// <summary>Реєстрації відвідувачів на конкретну подію.</summary>
[ApiController]
[Route("events/{eventId:int}/registrations")]
[Produces("application/json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
public sealed class RegistrationsController(RegistrationService service) : ControllerBase
{
    /// <summary>Повертає реєстрації події. Учасник бачить тільки свої, власник події і Admin бачать усі.</summary>
    /// <param name="eventId">Ідентифікатор події.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="200">Список реєстрацій (може бути порожнім).</response>
    /// <response code="404">Подію не знайдено.</response>
    [Authorize(Policy = "RegistrationsRead")]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RegistrationDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<RegistrationDto>>> GetAll(int eventId, CancellationToken ct) =>
        Ok(await service.GetByEventAsync(eventId, User.ToActor(), ct));

    /// <summary>Повертає одну реєстрацію події.</summary>
    /// <param name="eventId">Ідентифікатор події.</param>
    /// <param name="id">Ідентифікатор реєстрації.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="200">Реєстрацію знайдено.</response>
    /// <response code="404">Реєстрацію для цієї події не знайдено.</response>
    [Authorize(Policy = "RegistrationsRead")]
    [HttpGet("{id:int}")]
    [ProducesResponseType<RegistrationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<RegistrationDto>> GetById(int eventId, int id, CancellationToken ct) =>
        Ok(await service.GetByIdAsync(eventId, id, User.ToActor(), ct));

    /// <summary>Записує поточного користувача на подію. Ім'я та email беруться з профілю.</summary>
    /// <param name="eventId">Ідентифікатор події.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="201">Реєстрацію створено, підтвердження поставлено в чергу (jobId).</response>
    /// <response code="404">Подію або акаунт не знайдено.</response>
    /// <response code="409">Користувач уже зареєстрований на подію.</response>
    /// <response code="422">Місць немає або подія вже почалася.</response>
    [Authorize(Policy = nameof(Authority.RegistrationsCreateOwn))]
    [HttpPost]
    [ProducesResponseType<CreateRegistrationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<ActionResult<CreateRegistrationResponse>> Create(int eventId, CancellationToken ct)
    {
        var created = await service.CreateAsync(eventId, User.ToActor(), ct);
        return Created($"/events/{eventId}/registrations", created);
    }

    /// <summary>Оновлює ім'я відвідувача та стан реєстрації (власник події або Admin).</summary>
    /// <param name="eventId">Ідентифікатор події.</param>
    /// <param name="id">Ідентифікатор реєстрації.</param>
    /// <param name="request">Нові дані реєстрації.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="200">Реєстрацію оновлено.</response>
    /// <response code="400">Неправильні дані запиту.</response>
    /// <response code="404">Реєстрацію для цієї події не знайдено.</response>
    [Authorize(Policy = "EventsUpdate")]
    [HttpPut("{id:int}")]
    [Consumes("application/json")]
    [ProducesResponseType<RegistrationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<RegistrationDto>> Update(int eventId, int id, UpdateRegistrationRequest request, CancellationToken ct) =>
        Ok(await service.UpdateAsync(eventId, id, request, User.ToActor(), ct));

    /// <summary>Видаляє реєстрацію (власник події або Admin).</summary>
    /// <param name="eventId">Ідентифікатор події.</param>
    /// <param name="id">Ідентифікатор реєстрації.</param>
    /// <param name="ct">Токен скасування запиту.</param>
    /// <response code="204">Реєстрацію видалено.</response>
    /// <response code="404">Реєстрацію для цієї події не знайдено.</response>
    [Authorize(Policy = "EventsUpdate")]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(int eventId, int id, CancellationToken ct)
    {
        await service.DeleteAsync(eventId, id, User.ToActor(), ct);
        return NoContent();
    }
}
