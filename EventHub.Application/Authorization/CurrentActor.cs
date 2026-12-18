using EventHub.Domain.Entities;
using EventHub.Domain.Exceptions;

namespace EventHub.Application.Authorization;

public sealed record CurrentActor(Guid UserId, IReadOnlyCollection<string> Authorities)
{
    public bool Has(Authority authority) => Authorities.Contains(authority.ToString());

    public void Require(Authority authority)
    {
        if (!Has(authority))
            throw new ForbiddenException("The required authority is missing.");
    }

    public void RequireOwnerOrAny(Guid? ownerId, Authority own, Authority any)
    {
        if (!Has(any) && !(Has(own) && ownerId == UserId))
            throw new ForbiddenException("You do not have permission for this resource.");
    }
}
