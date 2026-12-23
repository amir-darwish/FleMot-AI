using FleMot.Api.Infrastructure.Db;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

using Testcontainers.PostgreSql;


namespace FleMot.Api.Tests;

public class FleMotApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgresContainer = new PostgreSqlBuilder("postgres:18").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // A setting, not a service: ValidateOnStart reads configuration before ConfigureTestServices runs.
        builder.UseSetting("Postgres:ConnectionString", _postgresContainer.GetConnectionString());
        // A fake key, so a test can never spend money with the real key from user-secrets.
        builder.UseSetting("Gemini:ApiKey", "unused");

        // No keys, so JwtBearer never calls Google and rejects every real token.
        // Configure, not PostConfigure: JwtBearer decides in its own PostConfigure whether to fetch keys over the network.
        builder.ConfigureTestServices(services =>
            services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                options.Configuration = new OpenIdConnectConfiguration()));
    }
    
    // TRUNCATE instead of DELETE: it empties the tables in one step and does not scan the rows.
    public async Task ResetDatabaseAsync()
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync("TRUNCATE TABLE users, word_entries, saved_words");
    }

    // TestAuthHandler signs every request in with the same uid, unless the request sets TestAuthHandler.UidHeader.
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