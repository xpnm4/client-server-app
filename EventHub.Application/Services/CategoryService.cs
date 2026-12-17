using EventHub.Application.DTOs;
using EventHub.Application.Interfaces;
using EventHub.Domain.Entities;
using EventHub.Domain.Exceptions;
using EventHub.Domain.Interfaces;

namespace EventHub.Application.Services;

public sealed class CategoryService(ICategoryRepository repository, ICategoryQueries queries)
{
    public Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct) => queries.GetAllAsync(ct);

    public async Task<CategoryDto> GetByIdAsync(int id, CancellationToken ct) =>
        await queries.GetByIdAsync(id, ct) ?? throw NotFound(id);

    public async Task<CategoryDto> CreateAsync(CategoryRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        await EnsureUniqueAsync(name, null, ct);
        var category = new Category { Name = name };
        await repository.AddAsync(category, ct);
        return new CategoryDto(category.Id, category.Name, 0);
    }

    public async Task<CategoryDto> UpdateAsync(int id, CategoryRequest request, CancellationToken ct)
    {
        var category = await repository.GetByIdAsync(id, ct) ?? throw NotFound(id);
        var name = request.Name.Trim();
        await EnsureUniqueAsync(name, id, ct);
        category.Name = name;
        await repository.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var category = await repository.GetByIdAsync(id, ct) ?? throw NotFound(id);
        if (await repository.HasEventsAsync(id, ct))
            throw new ConflictException($"Category '{category.Name}' has events and cannot be deleted.");
        await repository.DeleteAsync(category, ct);
    }

    private async Task EnsureUniqueAsync(string name, int? exceptId, CancellationToken ct)
    {
        if (await repository.NameExistsAsync(name, exceptId, ct))
            throw new ConflictException($"Category '{name}' already exists.");
    }

    private static NotFoundException NotFound(int id) => new($"Category with id '{id}' does not exist.");
}
