using EventHub.Application.Authorization;
using EventHub.Application.BackgroundJobs;
using EventHub.Application.DTOs;
using EventHub.Application.Exceptions;
using EventHub.Application.Interfaces;
using EventHub.Domain.Entities;
using EventHub.Domain.Exceptions;
using EventHub.Domain.Interfaces;

namespace EventHub.Application.Services;

public sealed class RegistrationService(
    IEventRepository events,
    IRegistrationRepository registrations,
    IEventQueries queries,
    IBackgroundTaskQueue taskQueue,
    IJobStatusStore jobStatusStore,
    IRegistrationConfirmationSender confirmationSender,
    IUserRepository userRepository)
{
    public async Task<IReadOnlyList<RegistrationDto>> GetByEventAsync(int eventId, CurrentActor actor, CancellationToken ct)
    {
        var eventItem = await events.GetByIdAsync(eventId, ct) ?? throw NotFound(eventId);
        var canReadEvent = CanReadEvent(eventItem, actor);
        if (!canReadEvent && !actor.Has(Authority.RegistrationsReadOwn))
            throw new ForbiddenException("You cannot read registrations for this event.");
        return await queries.GetRegistrationsAsync(eventId, canReadEvent ? null : actor.UserId, ct);
    }

    public async Task<CreateRegistrationResponse> CreateAsync(int eventId, CurrentActor actor, CancellationToken ct)
    {
        actor.Require(Authority.RegistrationsCreateOwn);
        var user = await userRepository.GetByIdAsync(actor.UserId, ct)
            ?? throw new NotFoundException("The authenticated account no longer exists.");
        var eventItem = await events.GetByIdAsync(eventId, ct) ?? throw NotFound(eventId);

        if (eventItem.Date <= DateTimeOffset.UtcNow)
            throw new EventAlreadyStartedException(eventId);

        var email = user.Email;
        if (await registrations.ExistsAsync(eventId, actor.UserId, ct))
            throw new ConflictException($"Attendee '{user.Email}' is already registered for event '{eventId}'.");

        if (await registrations.CountActiveByEventIdAsync(eventId, ct) >= eventItem.Capacity)
            throw new ValidationException("The event is at full capacity.");

        var registration = new Registration
        {
            EventId = eventId,
            UserId = actor.UserId,
            AttendeeName = user.FirstName,
            AttendeeEmail = email,
            Status = RegistrationStatus.Pending,
            RegisteredAt = DateTimeOffset.UtcNow
        };
        await registrations.AddAsync(registration, ct);

        var jobId = jobStatusStore.CreateJob();
        var statusStore = jobStatusStore;
        var sender = confirmationSender;
        await taskQueue.QueueAsync(token => ProcessConfirmationJobAsync(jobId, email, statusStore, sender, token));

        return new CreateRegistrationResponse(Map(registration), jobId);
    }

    private static async Task ProcessConfirmationJobAsync(
        Guid jobId,
        string attendeeEmail,
        IJobStatusStore statusStore,
        IRegistrationConfirmationSender sender,
        CancellationToken cancellationToken)
    {
        statusStore.SetStatus(jobId, BackgroundJobStatus.Processing);
        try
        {
            await sender.SendAsync(attendeeEmail, cancellationToken);
            statusStore.SetStatus(jobId, BackgroundJobStatus.Done);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            statusStore.SetStatus(jobId, BackgroundJobStatus.Cancelled);
            throw;
        }
        catch
        {
            statusStore.SetStatus(jobId, BackgroundJobStatus.Failed);
            throw;
        }
    }

    public async Task<RegistrationDto> GetByIdAsync(int eventId, int id, CurrentActor actor, CancellationToken ct)
    {
        var eventItem = await events.GetByIdAsync(eventId, ct) ?? throw NotFound(eventId);
        var registration = await registrations.GetByIdAsync(eventId, id, ct) ?? throw RegistrationNotFound(eventId, id);
        var ownRow = actor.Has(Authority.RegistrationsReadOwn) && registration.UserId == actor.UserId;
        if (!CanReadEvent(eventItem, actor) && !ownRow)
            throw new ForbiddenException("You cannot read this registration.");
        return Map(registration);
    }

    public async Task<RegistrationDto> UpdateAsync(int eventId, int id, UpdateRegistrationRequest request, CurrentActor actor, CancellationToken ct)
    {
        await RequireEventManagerAsync(eventId, actor, ct);
        var registration = await registrations.GetByIdAsync(eventId, id, ct) ?? throw RegistrationNotFound(eventId, id);
        registration.AttendeeName = request.AttendeeName.Trim();
        registration.Status = Enum.Parse<RegistrationStatus>(request.Status, ignoreCase: true);
        await registrations.SaveChangesAsync(ct);
        return Map(registration);
    }

    public async Task DeleteAsync(int eventId, int id, CurrentActor actor, CancellationToken ct)
    {
        await RequireEventManagerAsync(eventId, actor, ct);
        var registration = await registrations.GetByIdAsync(eventId, id, ct) ?? throw RegistrationNotFound(eventId, id);
        await registrations.DeleteAsync(registration, ct);
    }

    private static bool CanReadEvent(Event eventItem, CurrentActor actor) =>
        actor.Has(Authority.RegistrationsReadAny) ||
        (actor.Has(Authority.RegistrationsReadEvent) && eventItem.OrganizerId == actor.UserId);

    private async Task RequireEventManagerAsync(int eventId, CurrentActor actor, CancellationToken ct)
    {
        var eventItem = await events.GetByIdAsync(eventId, ct) ?? throw NotFound(eventId);
        actor.RequireOwnerOrAny(eventItem.OrganizerId, Authority.EventsUpdateOwn, Authority.EventsUpdateAny);
    }

    public static RegistrationDto Map(Registration r) =>
        new(r.Id, r.EventId, r.AttendeeName, r.AttendeeEmail, r.Status.ToString().ToLowerInvariant(), r.RegisteredAt);

    private static NotFoundException RegistrationNotFound(int eventId, int id) =>
        new($"Registration with id '{id}' does not exist for event '{eventId}'.");

    private static NotFoundException NotFound(int id) => new($"Event with id '{id}' does not exist.");
}
