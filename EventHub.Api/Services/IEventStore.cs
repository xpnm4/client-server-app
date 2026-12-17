using EventHub.Api.Contracts;
using EventHub.Api.Models;

namespace EventHub.Api.Services;

public interface IEventStore
{
    IReadOnlyCollection<Event> GetAll();
    IReadOnlyCollection<Event> Search(string title);
    Event? GetById(int id);
    Event Add(EventRequest request);
    Event? Update(int id, EventRequest request);
    bool Delete(int id);
}
