using EventHub.Application.DTOs;

namespace EventHub.Application.Interfaces;

public interface IEventQueries
{
    Task<PagedResult<EventDto>> GetPageAsync(EventQueryParameters parameters, CancellationToken cancellationToken);
    Task<EventDetailDto?> GetDetailAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<RegistrationDto>> GetRegistrationsAsync(int eventId, Guid? userId, CancellationToken cancellationToken);
}
