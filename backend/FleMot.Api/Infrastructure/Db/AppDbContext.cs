using FleMot.Api.Features.Users;
using FleMot.Api.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace FleMot.Api.Infrastructure.Db;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}