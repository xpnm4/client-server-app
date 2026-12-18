namespace EventHub.Domain.Entities;

public enum Authority
{
    RegistrationsCreateOwn, RegistrationsReadOwn,
    EventsCreate, EventsUpdateOwn, EventsCoverOwn, RegistrationsReadEvent,
    EventsUpdateAny, EventsCoverAny, EventsDeleteAny, RegistrationsReadAny,
    UsersRolesManage
}
