using EventHub.Application.DTOs;
using EventHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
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

    /// <summary>Перевіряє email і пароль та видає access token.</summary>
    /// <param name="request">Email і пароль.</param>
    /// <param name="cancellationToken">Токен скасування запиту.</param>
    /// <response code="200">Видано JWT і його час дії в секундах.</response>
    /// <response code="400">Дані не пройшли перевірку.</response>
    /// <response code="401">Неправильний email або пароль.</response>
    [HttpPost("login")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<TokenResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var token = await authService.LoginAsync(request, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
        return Ok(token);
    }

    /// <summary>Повертає дані поточного користувача з JWT.</summary>
    /// <response code="200">ID, email і ролі з токена.</response>
    /// <response code="401">Токена немає або він недійсний.</response>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType<CurrentUserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public ActionResult<CurrentUserDto> Me() =>
        Ok(new CurrentUserDto(
            User.FindFirst("sub")!.Value,
            User.FindFirst("email")!.Value,
            User.FindAll("role").Select(claim => claim.Value).ToArray(),
            User.FindAll("authority").Select(claim => claim.Value).ToArray()));

    /// <summary>Обмінює refresh token на нову пару токенів.</summary>
    /// <param name="request">Refresh token з попереднього входу.</param>
    /// <param name="cancellationToken">Токен скасування запиту.</param>
    /// <response code="200">Нова пара токенів, старий refresh token відкликано.</response>
    /// <response code="400">Порожній або задовгий refresh token.</response>
    /// <response code="401">Refresh token невідомий, відкликаний або прострочений.</response>
    [HttpPost("refresh")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult<TokenResponse>> Refresh(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";
        return Ok(await authService.RefreshAsync(request, cancellationToken));
    }

    /// <summary>Відкликає refresh token поточного користувача.</summary>
    /// <param name="request">Refresh token, який треба відкликати.</param>
    /// <param name="cancellationToken">Токен скасування запиту.</param>
    /// <response code="204">Сеанс завершено.</response>
    /// <response code="400">Порожній або задовгий refresh token.</response>
    /// <response code="401">Немає чинного access token.</response>
    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<IActionResult> Logout(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var userId))
            return Unauthorized();

        await authService.LogoutAsync(userId, request, cancellationToken);
        return NoContent();
    }
}
