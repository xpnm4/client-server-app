using EventHub.Api.Configuration;
using EventHub.Application.Services;
using EventHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHub.Api.Controllers;

/// <summary>Керування роллю Organizer (тільки Admin).</summary>
[ApiController]
[Route("users/{userId:guid}/roles")]
[Authorize(Policy = nameof(Authority.UsersRolesManage))]
[ProducesResponseType(StatusCodes.Status204NoContent)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
public sealed class UserRolesController(UserRoleService roles) : ControllerBase
{
    /// <summary>Надає користувачу роль Organizer.</summary>
    /// <param name="userId">ID користувача.</param>
    /// <param name="role">Тільки Organizer.</param>
    /// <param name="cancellationToken">Токен скасування запиту.</param>
    [HttpPut("{role}")]
    public Task<IActionResult> Grant(Guid userId, string role, CancellationToken cancellationToken) =>
        Set(userId, role, true, cancellationToken);

    /// <summary>Забирає в користувача роль Organizer.</summary>
    /// <param name="userId">ID користувача.</param>
    /// <param name="role">Тільки Organizer.</param>
    /// <param name="cancellationToken">Токен скасування запиту.</param>
    [HttpDelete("{role}")]
    public Task<IActionResult> Revoke(Guid userId, string role, CancellationToken cancellationToken) =>
        Set(userId, role, false, cancellationToken);

    private async Task<IActionResult> Set(Guid userId, string role, bool granted, CancellationToken cancellationToken)
    {
        if (role != nameof(UserRole.Organizer))
            return Problem(statusCode: 400, title: "Only Organizer membership can be managed through this API.");
        await roles.SetOrganizerAsync(userId, granted, User.ToActor(), cancellationToken);
        return NoContent();
    }
}
