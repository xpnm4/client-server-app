using EventHub.Application.Authorization;
using EventHub.Domain.Entities;
using EventHub.Domain.Exceptions;
using EventHub.Domain.Interfaces;

namespace EventHub.Application.Services;

public sealed class UserRoleService(IUserRepository users)
{
    public async Task SetOrganizerAsync(Guid userId, bool granted, CurrentActor actor, CancellationToken cancellationToken = default)
    {
        actor.Require(Authority.UsersRolesManage);
        if (await users.GetByIdAsync(userId, cancellationToken) is null)
            throw new NotFoundException("The user does not exist.");
        await users.SetOrganizerAsync(userId, granted, cancellationToken);
    }
}
