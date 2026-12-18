using EventHub.Application.Authorization;
using EventHub.Application.DTOs;
using EventHub.Application.Interfaces;
using EventHub.Application.Validation;
using EventHub.Domain.Entities;
using EventHub.Domain.Exceptions;
using EventHub.Domain.Interfaces;

namespace EventHub.Application.Services;

public sealed class EventService(
    IEventRepository repository,
    IEventQueries queries,
    ICoverImageStorage coverImageStorage,
    CoverImageUploadValidator coverImageUploadValidator,
    IGeocodingService geocodingService,
    IWeatherForecastService weatherForecastService,
    IUserRepository userRepository)
{
    public Task<PagedResult<EventDto>> GetPageAsync(EventQueryParameters parameters, CancellationToken ct) =>
        queries.GetPageAsync(parameters, ct);

    public async Task<EventDetailDto> GetByIdAsync(int id, CancellationToken ct) =>
        await queries.GetDetailAsync(id, ct) ?? throw NotFound(id);

    public Task<PagedResult<EventDto>> SearchAsync(string title, CancellationToken ct) =>
        queries.GetPageAsync(new EventQueryParameters { Search = title, PageSize = 100 }, ct);

    public async Task<EventDetailDto> CreateAsync(CreateEventRequest request, CurrentActor actor, CancellationToken ct)
    {
        actor.Require(Authority.EventsCreate);
        if (await userRepository.GetByIdAsync(actor.UserId, ct) is null)
            throw new NotFoundException("The authenticated account no longer exists.");
        await EnsureCategoryAsync(request.CategoryId, ct);
        var coordinates = await geocodingService.GeocodeAsync(request.Location, ct);
        var item = new Event { Latitude = coordinates?.Latitude, Longitude = coordinates?.Longitude, OrganizerId = actor.UserId };
        Apply(item, request);
        await repository.AddAsync(item, ct);
        return await GetByIdAsync(item.Id, ct);
    }

    public async Task<EventDetailDto> UpdateAsync(int id, CreateEventRequest request, CurrentActor actor, CancellationToken ct)
    {
        var existing = await GetRequiredEventAsync(id, ct);
        actor.RequireOwnerOrAny(existing.OrganizerId, Authority.EventsUpdateOwn, Authority.EventsUpdateAny);
        await EnsureCategoryAsync(request.CategoryId, ct);
        var item = new Event { Id = id, Latitude = existing.Latitude, Longitude = existing.Longitude, OrganizerId = existing.OrganizerId };
        if (!AddressNormalizer.AreEquivalent(existing.Location, request.Location))
        {
            var coordinates = await geocodingService.GeocodeAsync(request.Location, ct);
            item.Latitude = coordinates?.Latitude;
            item.Longitude = coordinates?.Longitude;
        }
        Apply(item, request);
        if (!await repository.UpdateAsync(item, ct)) throw NotFound(id);
        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CurrentActor actor, CancellationToken ct)
    {
        actor.Require(Authority.EventsDeleteAny);
        var eventItem = await GetRequiredEventAsync(id, ct);
        if (!await repository.DeleteAsync(id, ct)) throw NotFound(id);
        if (!string.IsNullOrWhiteSpace(eventItem.CoverImagePath))
            await coverImageStorage.DeleteAsync(eventItem.CoverImagePath);
    }

    public async Task<EventDetailDto> UploadCoverAsync(int id, CoverImageUpload? upload, CurrentActor actor, CancellationToken ct)
    {
        var eventItem = await GetRequiredEventAsync(id, ct);
        actor.RequireOwnerOrAny(eventItem.OrganizerId, Authority.EventsCoverOwn, Authority.EventsCoverAny);
        var extension = coverImageUploadValidator.ValidateAndGetExtension(upload);
        var previousCover = eventItem.CoverImagePath;
        var newCover = await coverImageStorage.SaveAsync(upload!.Content, extension);

        try
        {
            await repository.UpdateCoverAsync(id, newCover, ct);
        }
        catch
        {
            await coverImageStorage.DeleteAsync(newCover);
            throw;
        }

        if (!string.IsNullOrWhiteSpace(previousCover))
            await coverImageStorage.DeleteAsync(previousCover);

        return await GetByIdAsync(id, ct);
    }

    public async Task<CoverImageFile> GetCoverAsync(int id, CancellationToken ct)
    {
        var eventItem = await GetRequiredEventAsync(id, ct);
        if (string.IsNullOrWhiteSpace(eventItem.CoverImagePath))
            throw new NotFoundException($"Event with id '{id}' does not have a cover image.");
        return await coverImageStorage.OpenReadAsync(eventItem.CoverImagePath)
            ?? throw new NotFoundException($"The cover image for event with id '{id}' is unavailable.");
    }

    public async Task DeleteCoverAsync(int id, CurrentActor actor, CancellationToken ct)
    {
        var eventItem = await GetRequiredEventAsync(id, ct);
        actor.RequireOwnerOrAny(eventItem.OrganizerId, Authority.EventsCoverOwn, Authority.EventsCoverAny);
        if (string.IsNullOrWhiteSpace(eventItem.CoverImagePath))
            throw new NotFoundException($"Event with id '{id}' does not have a cover image.");
        await repository.UpdateCoverAsync(id, null, ct);
        await coverImageStorage.DeleteAsync(eventItem.CoverImagePath);
    }

    private async Task EnsureCategoryAsync(int categoryId, CancellationToken ct)
    {
        if (!await repository.CategoryExistsAsync(categoryId, ct))
            throw new ValidationException($"Category with id '{categoryId}' does not exist.");
    }

    public async Task<WeatherForecastDto> GetWeatherAsync(int id, CancellationToken ct)
    {
        var eventItem = await GetRequiredEventAsync(id, ct);
        if (eventItem.Latitude is null || eventItem.Longitude is null)
            throw new NotFoundException($"Event with id '{id}' does not have coordinates.");

        var date = DateOnly.FromDateTime(eventItem.Date.UtcDateTime);
        return await weatherForecastService.GetDailyForecastAsync(new Coordinates(eventItem.Latitude.Value, eventItem.Longitude.Value), date, ct)
            ?? throw new NotFoundException($"Weather forecast for {date:yyyy-MM-dd} is not available yet.");
    }

    private static void Apply(Event item, CreateEventRequest r)
    {
        item.Title = r.Title.Trim();
        item.Description = r.Description;
        item.Location = r.Location.Trim();
        item.Date = r.Date.ToUniversalTime();
        item.Capacity = r.Capacity;
        item.Organizer = r.Organizer.Trim();
        item.CategoryId = r.CategoryId;
    }

    private async Task<Event> GetRequiredEventAsync(int id, CancellationToken ct) =>
        await repository.GetByIdAsync(id, ct) ?? throw NotFound(id);

    private static NotFoundException NotFound(int id) => new($"Event with id '{id}' does not exist.");
}
