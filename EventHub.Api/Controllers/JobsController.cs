using EventHub.Application.DTOs;
using EventHub.Domain.Exceptions;
using EventHub.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EventHub.Api.Controllers;

/// <summary>Стан фонових задач.</summary>
[ApiController]
[Route("jobs")]
[Produces("application/json")]
public sealed class JobsController(IJobStatusStore jobStatusStore) : ControllerBase
{
    /// <summary>Повертає стан фонової задачі.</summary>
    /// <param name="id">Ідентифікатор задачі з відповіді на створення реєстрації.</param>
    /// <response code="200">Стан задачі: pending, processing, done, failed або cancelled.</response>
    /// <response code="404">Задачу не знайдено.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<JobStatusDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public ActionResult<JobStatusDto> GetById(Guid id)
    {
        var status = jobStatusStore.GetStatus(id)
            ?? throw new NotFoundException($"Background job with id '{id}' does not exist.");
        return Ok(new JobStatusDto(id, status.ToString().ToLowerInvariant()));
    }
}
