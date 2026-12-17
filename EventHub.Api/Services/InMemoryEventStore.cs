using EventHub.Api.Contracts;
using EventHub.Api.Models;

namespace EventHub.Api.Services;

public sealed class InMemoryEventStore : IEventStore
{
    private readonly object _sync = new();
    private readonly List<Event> _events =
    [
        new(1, "ASP.NET Core Meetup", "Зустріч про веб API", "Kyiv", DateTimeOffset.UtcNow.AddDays(30), 120),
        new(2, "Client-Server Workshop", null, "Dnipro", DateTimeOffset.UtcNow.AddDays(45), 40)
    ];
    private int _nextId = 3;

    public IReadOnlyCollection<Event> GetAll()
    {
        lock (_sync) return _events.ToArray();
    }

    public IReadOnlyCollection<Event> Search(string title)
    {
        lock (_sync) return _events.Where(x => x.Title.Contains(title, StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    public Event? GetById(int id)
    {
        lock (_sync) return _events.FirstOrDefault(x => x.Id == id);
    }

    public Event Add(EventRequest request)
    {
        lock (_sync)
        {
            var item = new Event(_nextId++, request.Title, request.Description, request.Location, request.Date, request.Capacity);
            _events.Add(item);
            return item;
        }
    }

    public Event? Update(int id, EventRequest request)
    {
        lock (_sync)
        {
            var index = _events.FindIndex(x => x.Id == id);
            if (index < 0) return null;
            var updated = new Event(id, request.Title, request.Description, request.Location, request.Date, request.Capacity);
            _events[index] = updated;
            return updated;
        }
    }

    public bool Delete(int id)
    {
        lock (_sync)
        {
            var item = _events.FirstOrDefault(x => x.Id == id);
            return item is not null && _events.Remove(item);
        }
    }
}
