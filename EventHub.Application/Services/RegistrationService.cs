using EventHub.Application.DTOs;
using EventHub.Application.Interfaces;
using EventHub.Domain.Entities;
using EventHub.Domain.Interfaces;

namespace EventHub.Application.Services;

public sealed class RegistrationService(IEventRepository events, IRegistrationRepository registrations, IEventQueries queries)
{
    public async Task<IReadOnlyList<RegistrationDto>?> GetByEventAsync(int eventId, CancellationToken ct)
    {
        if (await events.GetByIdAsync(eventId, ct) is null) return null;
        return await queries.GetRegistrationsAsync(eventId, ct);
    }

    public async Task<RegistrationDto?> CreateAsync(int eventId, CreateRegistrationRequest request, CancellationToken ct)
    {
        if (await events.GetByIdAsync(eventId, ct) is null) return null;
        var registration = new Registration
        {
            EventId = eventId,
            AttendeeName = request.AttendeeName.Trim(),
            AttendeeEmail = request.AttendeeEmail.Trim().ToLowerInvariant(),
            Status = RegistrationStatus.Pending,
            RegisteredAt = DateTimeOffset.UtcNow
        };
        await registrations.AddAsync(registration, ct);
        return Map(registration);
    }

    public static RegistrationDto Map(Registration r) =>
        new(r.Id, r.EventId, r.AttendeeName, r.AttendeeEmail, r.Status.ToString().ToLowerInvariant(), r.RegisteredAt);
}
