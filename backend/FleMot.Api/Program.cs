using System.Diagnostics;
using System.Globalization;
using System.Threading.RateLimiting;

using FleMot.Api.Features.Search;
using FleMot.Api.Features.Users;
using FleMot.Api.Features.Words;
using FleMot.Api.Infrastructure.Db;
using FleMot.Api.Infrastructure.Gemini;
using FleMot.Api.Shared.Auth;
using FleMot.Api.Shared.Errors;
using FleMot.Api.Shared.Persistence;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "FleMot API", Version = "v1" });

    options.AddSecurityDefinition("Bearer",
        new OpenApiSecurityScheme
        {
            In = ParameterLocation.Header,
            Description = "Please enter a valid token",
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            BearerFormat = "JWT",
            Scheme = "bearer"
        });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            new string[] { }
        }
    });
});

builder.Services.AddOptions<FirebaseOptions>()
    .Bind(builder.Configuration.GetSection(FirebaseOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<PostgresOptions>()
    .Bind(builder.Configuration.GetSection(PostgresOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<LanguageOptions>()
    .Bind(builder.Configuration.GetSection(LanguageOptions.SectionName))
    .ValidateDataAnnotations()
    .Validate(options =>
            options.SupportedLearningLanguages.Contains(options.DefaultLearningLanguage)
            && options.SupportedTranslationLanguages.Contains(options.DefaultTranslationLanguage),
        "Each default language must be in its supported list.")
    .Validate(options =>
            options.DefaultLearningLanguage != options.DefaultTranslationLanguage,
        "The default learning and translation languages must differ.")
    .ValidateOnStart();

// ValidateDataAnnotations does not look inside nested objects, so each plan is checked here.
builder.Services.AddOptions<PlanLimitsOptions>()
    .Bind(builder.Configuration.GetSection(PlanLimitsOptions.SectionName))
    .Validate(options => new[] { options.Standard, options.Premium }.All(limit =>
            limit.ExamplesPerWord > 0
            && limit.MaxSavedWords is null or > 0
            && limit.SearchesPerDay > 0),
        "Every plan needs ExamplesPerWord > 0 and SearchesPerDay > 0. MaxSavedWords must be empty or > 0.")
    .ValidateOnStart();

builder.Services.AddOptions<SearchRateLimitOptions>()
    .Bind(builder.Configuration.GetSection(SearchRateLimitOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<GeminiOptions>()
    .Bind(builder.Configuration.GetSection(GeminiOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddDbContext<AppDbContext>((IServiceProvider sp, DbContextOptionsBuilder options) =>
{
    PostgresOptions postgresOptions = sp.GetRequiredService<IOptions<PostgresOptions>>().Value;
    options.UseNpgsql(postgresOptions.ConnectionString);
});

builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IWordEntryRepository, WordEntryRepository>();
builder.Services.AddScoped<ISavedWordRepository, SavedWordRepository>();
builder.Services.AddScoped<UserService>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<WordCorrectionCache>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<DailySearchCounter>();
builder.Services.AddScoped<SearchService>();
builder.Services.AddScoped<SavedWordService>();

builder.Services.AddHttpClient<IExampleGenerator, GeminiExampleGenerator>((IServiceProvider sp, HttpClient client) =>
{
    GeminiOptions geminiOptions = sp.GetRequiredService<IOptions<GeminiOptions>>().Value;
    client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/v1beta/");
    client.Timeout = TimeSpan.FromSeconds(geminiOptions.TimeoutSeconds);

    // A header, not the URL: URLs end up in logs (ADR 0005).
    client.DefaultRequestHeaders.Add("x-goog-api-key", geminiOptions.ApiKey);
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<FirebaseOptions>>((jwtOptions, firebaseOptions) =>
    {
        string projectId = firebaseOptions.Value.ProjectId;

        jwtOptions.Authority = $"https://securetoken.google.com/{projectId}";
        jwtOptions.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = $"https://securetoken.google.com/{projectId}",
            ValidateAudience = true,
            ValidAudience = projectId,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(5)
        };
    });

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:8081", "http://10.0.2.2:8081")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddRateLimiter(options =>
{
    // The default is 503, which would tell the client that the server is down.
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("search", httpContext =>
    {
        int limit = httpContext.RequestServices
            .GetRequiredService<IOptions<SearchRateLimitOptions>>()
            .Value.SearchesPerMinute;

        return RateLimitPartition.GetFixedWindowLimiter(
            httpContext.User.GetFirebaseUid(),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit,
                Window = TimeSpan.FromMinutes(1)
            });
    });

    // The limiter knows the wait time but does not send it. UseStatusCodePages writes the body.
    options.OnRejected = (context, _) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
        {
            // Whole seconds, rounded up, so a client never retries a moment too early.
            int seconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
            context.HttpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        }

        return ValueTask.CompletedTask;
    };
});

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        if (context.HttpContext.Response.StatusCode == StatusCodes.Status401Unauthorized)
        {
            context.ProblemDetails.Extensions.TryAdd("code", "unauthorized");
        }
        // TryAdd keeps daily_search_limit_reached, the other 429, which GlobalExceptionHandler has already set.
        else if (context.HttpContext.Response.StatusCode == StatusCodes.Status429TooManyRequests)
        {
            context.ProblemDetails.Extensions.TryAdd("code", "rate_limited");
        }
        // The type, not the status: MVC runs this callback before it sets the response status to 400.
        else if (context.ProblemDetails is HttpValidationProblemDetails)
        {
            context.ProblemDetails.Extensions.TryAdd("code", "validation_failed");
        }
    };
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

WebApplication app = builder.Build();

// Before app.Run, so the API never takes a request while the schema is behind the code.
// Safe only while one API instance runs; tests without a database turn it off.
PostgresOptions postgresOptions = app.Services.GetRequiredService<IOptions<PostgresOptions>>().Value;
if (postgresOptions.MigrateOnStartUp)
{
    await using AsyncServiceScope scope = app.Services.CreateAsyncScope();
    AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
}

// First in the pipeline, so it catches exceptions from every middleware after it.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "FleMot API v1"));
}


app.UseRouting();
app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
// After authorization: the limiter counts per user, so it needs a signed-in user.
app.UseRateLimiter();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program
{
}