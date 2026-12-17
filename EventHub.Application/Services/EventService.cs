using EventHub.Application.DTOs;
using EventHub.Application.Interfaces;
using EventHub.Domain.Entities;
using EventHub.Domain.Exceptions;
using EventHub.Domain.Interfaces;

namespace EventHub.Application.Services;

public sealed class EventService(IEventRepository repository, IEventQueries queries)
{
    public Task<PagedResult<EventDto>> GetPageAsync(EventQueryParameters parameters, CancellationToken ct) =>
        queries.GetPageAsync(parameters, ct);

    public async Task<EventDetailDto> GetByIdAsync(int id, CancellationToken ct) =>
        await queries.GetDetailAsync(id, ct) ?? throw NotFound(id);

    public Task<PagedResult<EventDto>> SearchAsync(string title, CancellationToken ct) =>
        queries.GetPageAsync(new EventQueryParameters { Search = title, PageSize = 100 }, ct);

    public async Task<EventDetailDto> CreateAsync(CreateEventRequest request, CancellationToken ct)
    {
        await EnsureCategoryAsync(request.CategoryId, ct);
        var item = new Event();
        Apply(item, request);
        await repository.AddAsync(item, ct);
        return await GetByIdAsync(item.Id, ct);
    }

    public async Task<EventDetailDto> UpdateAsync(int id, CreateEventRequest request, CancellationToken ct)
    {
        await EnsureCategoryAsync(request.CategoryId, ct);
        var item = new Event { Id = id };
        Apply(item, request);
        if (!await repository.UpdateAsync(item, ct)) throw NotFound(id);
        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        if (!await repository.DeleteAsync(id, ct)) throw NotFound(id);
    }

    private async Task EnsureCategoryAsync(int categoryId, CancellationToken ct)
    {
        if (!await repository.CategoryExistsAsync(categoryId, ct))
            throw new ValidationException($"Category with id '{categoryId}' does not exist.");
    }

    private static void Apply(Event item, CreateEventRequest r)
    {
        item.Title = r.Title.Trim();
        item.Description = r.Description;
        item.Location = r.Location.Trim();
        item.Date = r.Date;
        item.Capacity = r.Capacity;
        item.Organizer = r.Organizer.Trim();
        item.CategoryId = r.CategoryId;
    }

    private static NotFoundException NotFound(int id) => new($"Event with id '{id}' does not exist.");
}
