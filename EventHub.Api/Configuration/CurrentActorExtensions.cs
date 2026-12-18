using System.Security.Claims;
using EventHub.Application.Authorization;
using EventHub.Application.Exceptions;

namespace EventHub.Api.Configuration;

public static class CurrentActorExtensions
{
    public static CurrentActor ToActor(this ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(principal.FindFirst("sub")?.Value, out var id) || id == Guid.Empty)
            throw new InvalidCredentialsException();

        return new CurrentActor(id, principal.FindAll("authority").Select(claim => claim.Value).ToArray());
    }
}
