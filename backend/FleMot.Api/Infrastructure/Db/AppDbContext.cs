using FleMot.Api.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace FleMot.Api.Infrastructure.Db;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
}