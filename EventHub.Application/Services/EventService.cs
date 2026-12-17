using EventHub.Application.DTOs;
using EventHub.Domain.Entities;
using EventHub.Domain.Interfaces;

namespace EventHub.Application.Services;

public sealed class EventService(IEventRepository repository)
{
    public async Task<IReadOnlyList<EventDto>> GetAllAsync(CancellationToken ct) =>
        (await repository.GetAllAsync(ct)).Select(Map).ToList();

    public async Task<IReadOnlyList<EventDto>> SearchAsync(string title, CancellationToken ct) =>
        (await repository.SearchAsync(title.Trim(), ct)).Select(Map).ToList();

    public async Task<EventDto?> GetByIdAsync(int id, CancellationToken ct)
    {
        var item = await repository.GetByIdAsync(id, ct);
        return item is null ? null : Map(item);
    }

    public async Task<EventDto> CreateAsync(EventRequest request, CancellationToken ct)
    {
        var item = new Event();
        Apply(item, request);
        await repository.AddAsync(item, ct);
        return Map(item);
    }

    public async Task<EventDto?> UpdateAsync(int id, EventRequest request, CancellationToken ct)
    {
        var item = new Event { Id = id };
        Apply(item, request);
        if (!await repository.UpdateAsync(item, ct)) return null;
        return await GetByIdAsync(id, ct);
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

    private static EventDto Map(Event e) =>
        new(e.Id, e.Title, e.Description, e.Location, e.Date, e.Capacity, e.Organizer, e.CategoryId, e.CreatedAt);
}
