using EventHub.Domain.Entities;
using EventHub.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Infrastructure.Persistence.Repositories;

public sealed class CategoryRepository(AppDbContext db) : ICategoryRepository
{
    public Task<Category?> GetByIdAsync(int id, CancellationToken ct) =>
        db.Categories.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> NameExistsAsync(string name, int? exceptId, CancellationToken ct) =>
        db.Categories.AnyAsync(x => EF.Functions.ILike(x.Name, name) && x.Id != exceptId, ct);

    public Task<bool> HasEventsAsync(int id, CancellationToken ct) =>
        db.Events.AnyAsync(x => x.CategoryId == id, ct);

    public async Task AddAsync(Category category, CancellationToken ct)
    {
        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);
    }

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    public async Task DeleteAsync(Category category, CancellationToken ct)
    {
        db.Categories.Remove(category);
        await db.SaveChangesAsync(ct);
    }
}
