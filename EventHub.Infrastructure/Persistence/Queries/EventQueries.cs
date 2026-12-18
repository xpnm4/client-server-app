using EventHub.Application.DTOs;
using EventHub.Application.Interfaces;
using EventHub.Application.Services;
using EventHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Infrastructure.Persistence.Queries;

public sealed class EventQueries(AppDbContext db) : IEventQueries
{
    public async Task<PagedResult<EventDto>> GetPageAsync(EventQueryParameters p, CancellationToken ct)
    {
        IQueryable<Event> query = db.Events.AsNoTracking();

        if (p.CategoryId.HasValue)
            query = query.Where(x => x.CategoryId == p.CategoryId.Value);
        if (!string.IsNullOrWhiteSpace(p.Search))
            query = query.Where(x => EF.Functions.ILike(x.Title, $"%{p.Search.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(p.Location))
            query = query.Where(x => EF.Functions.ILike(x.Location, p.Location.Trim()));
        if (p.DateFrom.HasValue)
        {
            var from = new DateTimeOffset(p.DateFrom.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
            query = query.Where(x => x.Date >= from);
        }
        if (p.DateTo.HasValue)
        {
            var to = new DateTimeOffset(p.DateTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
            query = query.Where(x => x.Date < to);
        }

        query = (p.SortBy.ToLowerInvariant(), p.Order.ToLowerInvariant()) switch
        {
            ("title", "asc") => query.OrderBy(x => x.Title).ThenBy(x => x.Id),
            ("title", "desc") => query.OrderByDescending(x => x.Title).ThenBy(x => x.Id),
            ("date", "desc") => query.OrderByDescending(x => x.Date).ThenBy(x => x.Id),
            _ => query.OrderBy(x => x.Date).ThenBy(x => x.Id)
        };

        var page = Math.Max(p.Page, 1);
        var pageSize = Math.Clamp(p.PageSize, 1, 100);
        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new EventDto(e.Id, e.Title, e.Description, e.Location, e.Latitude, e.Longitude, e.Date, e.Capacity, e.Organizer, e.CategoryId, e.Category.Name,
                e.Registrations.Count(r => r.Status != RegistrationStatus.Cancelled), e.CreatedAt,
                e.CoverImagePath == null ? null : "/events/" + e.Id + "/cover"))
            .ToListAsync(ct);

        return new PagedResult<EventDto>(items, total, page, pageSize);
    }

    public async Task<EventDetailDto?> GetDetailAsync(int id, CancellationToken ct)
    {
        var e = await db.Events.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.Id, x.Title, x.Description, x.Location, x.Latitude, x.Longitude, x.Date, x.Capacity, x.Organizer, x.CategoryId, CategoryName = x.Category.Name, x.CreatedAt, x.CoverImagePath, x.OrganizerId, RegistrationCount = x.Registrations.Count(r => r.Status != RegistrationStatus.Cancelled) })
            .FirstOrDefaultAsync(ct);
        if (e is null) return null;
        return new EventDetailDto(e.Id, e.Title, e.Description, e.Location, e.Latitude, e.Longitude, e.Date, e.Capacity, e.Organizer, e.CategoryId, e.CategoryName, e.CreatedAt,
            e.CoverImagePath == null ? null : $"/events/{e.Id}/cover", e.OrganizerId, e.RegistrationCount);
    }

    public async Task<IReadOnlyList<RegistrationDto>> GetRegistrationsAsync(int eventId, Guid? userId, CancellationToken ct)
    {
        var list = await db.Registrations.AsNoTracking()
            .Where(r => r.EventId == eventId)
            .Where(r => userId == null || r.UserId == userId)
            .OrderByDescending(r => r.RegisteredAt).ThenBy(r => r.Id)
            .ToListAsync(ct);
        return list.Select(RegistrationService.Map).ToList();
    }
}
