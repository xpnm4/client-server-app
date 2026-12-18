using EventHub.Application.Authorization;
using EventHub.Domain.Entities;
using EventHub.Domain.Exceptions;

namespace EventHub.Tests.Unit;

public sealed class AuthorizationTests
{
    [Fact]
    public void RoleAuthorities_HaveExpectedCounts()
    {
        Assert.Equal(2, RoleAuthorities.ForRole(UserRole.Attendee).Count);
        Assert.Equal(4, RoleAuthorities.ForRole(UserRole.Organizer).Count);
        Assert.Equal(11, RoleAuthorities.ForRole(UserRole.Admin).Count);
        Assert.Empty(RoleAuthorities.ForRole((UserRole)99));
    }

    [Fact]
    public void RequireOwnerOrAny_ChecksOwner()
    {
        var me = Guid.NewGuid();
        var organizer = new CurrentActor(me, [nameof(Authority.EventsUpdateOwn)]);
        var admin = new CurrentActor(Guid.NewGuid(), [nameof(Authority.EventsUpdateAny)]);

        organizer.RequireOwnerOrAny(me, Authority.EventsUpdateOwn, Authority.EventsUpdateAny);
        admin.RequireOwnerOrAny(me, Authority.EventsUpdateOwn, Authority.EventsUpdateAny);
        Assert.Throws<ForbiddenException>(() => organizer.RequireOwnerOrAny(Guid.NewGuid(), Authority.EventsUpdateOwn, Authority.EventsUpdateAny));
        Assert.Throws<ForbiddenException>(() => organizer.RequireOwnerOrAny(null, Authority.EventsUpdateOwn, Authority.EventsUpdateAny));
    }
}
