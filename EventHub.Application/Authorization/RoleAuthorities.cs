using EventHub.Domain.Entities;

namespace EventHub.Application.Authorization;

public static class RoleAuthorities
{
    public static IReadOnlyList<Authority> ForRole(UserRole role) => role switch
    {
        UserRole.Attendee => [Authority.RegistrationsCreateOwn, Authority.RegistrationsReadOwn],
        UserRole.Organizer =>
        [
            Authority.EventsCreate, Authority.EventsUpdateOwn,
            Authority.EventsCoverOwn, Authority.RegistrationsReadEvent
        ],
        UserRole.Admin =>
        [
            Authority.RegistrationsCreateOwn, Authority.RegistrationsReadOwn,
            Authority.EventsCreate, Authority.EventsUpdateOwn,
            Authority.EventsCoverOwn, Authority.RegistrationsReadEvent,
            Authority.EventsUpdateAny, Authority.EventsCoverAny,
            Authority.EventsDeleteAny, Authority.RegistrationsReadAny,
            Authority.UsersRolesManage
        ],
        _ => []
    };
}
