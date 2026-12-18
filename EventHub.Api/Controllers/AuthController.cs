using EventHub.Application.DTOs;
using EventHub.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventHub.Api.Controllers;

/// <summary>Облікові записи користувачів.</summary>
[ApiController]
[Route("auth")]
[Produces("application/json")]
public sealed class AuthController(AuthService authService) : ControllerBase
{
    /// <summary>Створює обліковий запис з роллю Attendee.</summary>
    /// <param name="request">Email, пароль, ім'я, прізвище і необов'язкове DisplayName.</param>
    /// <param name="cancellationToken">Токен скасування запиту.</param>
    /// <response code="201">Обліковий запис створено.</response>
    /// <response code="400">Дані не пройшли перевірку.</response>
    /// <response code="409">Email уже зайнятий.</response>
    [HttpPost("register")]
    [ProducesResponseType<UserDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<UserDto>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var user = await authService.RegisterAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, user);
    }

    /// <summary>Перевіряє email і пароль. Токен поки не видається.</summary>
    /// <param name="request">Email і пароль.</param>
    /// <param name="cancellationToken">Токен скасування запиту.</param>
    /// <response code="200">Дані правильні, повертається профіль.</response>
    /// <response code="400">Дані не пройшли перевірку.</response>
    /// <response code="401">Неправильний email або пароль.</response>
    [HttpPost("login")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<UserDto>> Login(LoginRequest request, CancellationToken cancellationToken) =>
        Ok(await authService.LoginAsync(request, cancellationToken));
}
