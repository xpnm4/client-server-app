using EventHub.Domain.Entities;
using EventHub.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Infrastructure.Persistence.Repositories;

public sealed class RegistrationRepository(AppDbContext db) : IRegistrationRepository
{
    public Task<bool> ExistsAsync(int eventId, string email, CancellationToken ct) =>
        db.Registrations.AnyAsync(x => x.EventId == eventId && x.AttendeeEmail == email, ct);

    public Task<int> CountActiveByEventIdAsync(int eventId, CancellationToken ct) =>
        db.Registrations.CountAsync(x => x.EventId == eventId && x.Status != RegistrationStatus.Cancelled, ct);

    public Task<Registration?> GetByIdAsync(int eventId, int id, CancellationToken ct) =>
        db.Registrations.FirstOrDefaultAsync(x => x.EventId == eventId && x.Id == id, ct);

    public async Task AddAsync(Registration registration, CancellationToken ct)
    {
        db.Registrations.Add(registration);
        await db.SaveChangesAsync(ct);
    }

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    public async Task DeleteAsync(Registration registration, CancellationToken ct)
    {
        db.Registrations.Remove(registration);
        await db.SaveChangesAsync(ct);
    }
}
