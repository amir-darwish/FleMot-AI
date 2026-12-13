using FleMot.Api.Infrastructure.Db;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Testcontainers.PostgreSql;


namespace FleMot.Api.Tests;

public class FleMotApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgresContainer = new PostgreSqlBuilder("postgres:18").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // A setting, not a service: ValidateOnStart reads configuration before ConfigureTestServices runs.
        builder.UseSetting("Postgres:ConnectionString", _postgresContainer.GetConnectionString());
    }
    
    // TRUNCATE instead of DELETE: it empties the table in one step and does not scan the rows.
    public async Task ResetDatabaseAsync()
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync("TRUNCATE TABLE users");
    }

    // TestAuthHandler signs every request in with the same uid, so two calls are the same user.
    public HttpClient CreateSignedInClient() =>
        WithWebHostBuilder(builder =>
                builder.ConfigureTestServices(services =>
                    services.AddAuthentication("Test")
                        .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { })))
            .CreateClient();

    public async Task InitializeAsync()
    {
        await _postgresContainer.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        await _postgresContainer.StopAsync();
    }
}