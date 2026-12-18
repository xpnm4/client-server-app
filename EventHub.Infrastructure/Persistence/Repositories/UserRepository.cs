using EventHub.Domain.Entities;
using EventHub.Domain.Exceptions;
using EventHub.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EventHub.Infrastructure.Persistence.Repositories;

public sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        dbContext.Users.AsNoTracking()
            .Include(user => user.Roles)
            .SingleOrDefaultAsync(user => user.Email == normalizedEmail, cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        dbContext.Users.Add(user);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_Users_Email"
        })
        {
            throw new ConflictException("An account with this email already exists.");
        }
    }

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Users.AsNoTracking().Include(user => user.Roles)
            .SingleOrDefaultAsync(user => user.Id == id, cancellationToken);

    public async Task SetOrganizerAsync(Guid id, bool granted, CancellationToken cancellationToken = default)
    {
        var role = UserRole.Organizer.ToString();
        if (granted)
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO \"UserRoles\" (\"UserId\", \"Role\") VALUES ({id}, {role}) ON CONFLICT DO NOTHING",
                cancellationToken);
        else
            await dbContext.Set<UserRoleAssignment>()
                .Where(item => item.UserId == id && item.Role == UserRole.Organizer)
                .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<bool> GrantAdminAsync(string normalizedEmail, CancellationToken cancellationToken = default)
    {
        var user = await GetByEmailAsync(normalizedEmail, cancellationToken);
        if (user is null)
            return false;

        var role = UserRole.Admin.ToString();
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO \"UserRoles\" (\"UserId\", \"Role\") VALUES ({user.Id}, {role}) ON CONFLICT DO NOTHING",
            cancellationToken);
        return true;
    }
}
