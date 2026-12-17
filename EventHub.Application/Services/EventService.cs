using EventHub.Application.DTOs;
using EventHub.Application.Interfaces;
using EventHub.Domain.Entities;
using EventHub.Domain.Interfaces;

namespace EventHub.Application.Services;

public sealed class EventService(IEventRepository repository, IEventQueries queries)
{
    public Task<PagedResult<EventDto>> GetPageAsync(EventQueryParameters parameters, CancellationToken ct) =>
        queries.GetPageAsync(parameters, ct);

    public Task<EventDetailDto?> GetByIdAsync(int id, CancellationToken ct) => queries.GetDetailAsync(id, ct);

    public async Task<PagedResult<EventDto>> SearchAsync(string title, CancellationToken ct) =>
        await queries.GetPageAsync(new EventQueryParameters { Search = title, PageSize = 100 }, ct);

    public async Task<EventDetailDto> CreateAsync(EventRequest request, CancellationToken ct)
    {
        var item = new Event();
        Apply(item, request);
        await repository.AddAsync(item, ct);
        return (await queries.GetDetailAsync(item.Id, ct))!;
    }

    public async Task<EventDetailDto?> UpdateAsync(int id, EventRequest request, CancellationToken ct)
    {
        var item = new Event { Id = id };
        Apply(item, request);
        if (!await repository.UpdateAsync(item, ct)) return null;
        return await queries.GetDetailAsync(id, ct);
    }

    public Task<bool> DeleteAsync(int id, CancellationToken ct) => repository.DeleteAsync(id, ct);

    private static void Apply(Event item, EventRequest r)
    {
        item.Title = r.Title;
        item.Description = r.Description;
        item.Location = r.Location;
        item.Date = r.Date;
        item.Capacity = r.Capacity;
        item.Organizer = r.Organizer;
        item.CategoryId = r.CategoryId;
    }
}
