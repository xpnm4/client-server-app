using EventHub.Domain.Entities;
using EventHub.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Infrastructure.Persistence.Repositories;

public sealed class EventRepository(AppDbContext db) : IEventRepository
{
    public async Task<IReadOnlyList<Event>> GetAllAsync(CancellationToken ct) =>
        await db.Events.AsNoTracking().OrderBy(x => x.Id).ToListAsync(ct);

    public async Task<IReadOnlyList<Event>> SearchAsync(string title, CancellationToken ct) =>
        await db.Events.AsNoTracking().Where(x => EF.Functions.ILike(x.Title, $"%{title}%")).OrderBy(x => x.Id).ToListAsync(ct);

    public Task<Event?> GetByIdAsync(int id, CancellationToken ct) =>
        db.Events.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task AddAsync(Event eventItem, CancellationToken ct)
    {
        db.Events.Add(eventItem);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> UpdateAsync(Event eventItem, CancellationToken ct)
    {
        var existing = await db.Events.FirstOrDefaultAsync(x => x.Id == eventItem.Id, ct);
        if (existing is null) return false;
        existing.Title = eventItem.Title;
        existing.Description = eventItem.Description;
        existing.Location = eventItem.Location;
        existing.Date = eventItem.Date;
        existing.Capacity = eventItem.Capacity;
        existing.Organizer = eventItem.Organizer;
        existing.CategoryId = eventItem.CategoryId;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var existing = await db.Events.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (existing is null) return false;
        db.Events.Remove(existing);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
