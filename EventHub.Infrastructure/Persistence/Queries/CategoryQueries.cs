using EventHub.Application.DTOs;
using EventHub.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Infrastructure.Persistence.Queries;

public sealed class CategoryQueries(AppDbContext db) : ICategoryQueries
{
    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct) =>
        await db.Categories.AsNoTracking().OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new CategoryDto(x.Id, x.Name, x.Events.Count))
            .ToListAsync(ct);

    public Task<CategoryDto?> GetByIdAsync(int id, CancellationToken ct) =>
        db.Categories.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new CategoryDto(x.Id, x.Name, x.Events.Count))
            .FirstOrDefaultAsync(ct);
}
