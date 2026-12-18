using FleMot.Api.Features.Users;
using FleMot.Api.Shared.Errors;
using FleMot.Api.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace FleMot.Api.Infrastructure.Db;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();

    // Services must not know EF Core or PostgreSQL exceptions (ADR 0003).
    async Task<int> IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ux_users_firebase_uid",
        })
        {
            throw new UserAlreadyExistsException();
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}