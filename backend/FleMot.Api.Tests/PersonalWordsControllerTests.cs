using System.Net;
using System.Net.Http.Json;

using FleMot.Api.Models.DTOs;
using FleMot.Api.Models.Entites;

using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;

using MongoDB.Driver;

namespace FleMot.Api.Tests;

[Collection("Sequential")]
public class PersonalWordsControllerTests : IClassFixture<FleMotApiFactory>, IAsyncLifetime
{
    private readonly FleMotApiFactory _factory;
    private readonly IServiceScopeFactory _scopeFactory;

    public PersonalWordsControllerTests(FleMotApiFactory factory)
    {
        _factory = factory;
        _scopeFactory = _factory.Services.GetRequiredService<IServiceScopeFactory>();
    }

    // This method runs before each test to ensure a clean database state
    public async Task InitializeAsync()
    {
        using IServiceScope scope = _scopeFactory.CreateScope();
        IMongoDatabase db = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();
        await db.Client.DropDatabaseAsync("TestDb");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private HttpClient CreateAuthenticatedClient()
    {
        return _factory.CreateClientWithServices(services =>
        {
            services.AddAuthentication("Test")
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
        });
    }

    [Fact]
    public async Task SaveWord_WhenUserIsStandardAndAtLimit_ShouldReturnForbidden()
    {
        HttpClient client = CreateAuthenticatedClient();
        using IServiceScope scope = _scopeFactory.CreateScope();
        IMongoDatabase db = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();
        await db.GetCollection<User>("users")
            .InsertOneAsync(new User { AuthId = "test-auth-id", Role = "standard", WordCount = 10 });

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/personalwords",
            new SaveWordRequest("mot_numero_11", Array.Empty<ExamplePairDto>()));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task SaveWord_WhenUserIsStandardAndWithinLimit_ShouldReturnOk()
    {
        HttpClient client = CreateAuthenticatedClient();
        using IServiceScope scope = _scopeFactory.CreateScope();
        IMongoDatabase db = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();
        await db.GetCollection<User>("users")
            .InsertOneAsync(new User { AuthId = "test-auth-id", Role = "standard", WordCount = 5 });

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/personalwords",
            new SaveWordRequest("mot_numero_6", Array.Empty<ExamplePairDto>()));

      
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        PersonalWord? savedWord = await response.Content.ReadFromJsonAsync<PersonalWord>();
        Assert.NotNull(savedWord);
        Assert.Equal("mot_numero_6", savedWord.Word);
    }

    [Fact]
    public async Task SaveWord_WhenUserIsPremiumAndOverLimit_ShouldReturnOk()
    {
        HttpClient client = CreateAuthenticatedClient();
        using IServiceScope scope = _scopeFactory.CreateScope();
        IMongoDatabase db = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();
        await db.GetCollection<User>("users")
            .InsertOneAsync(new User { AuthId = "test-auth-id", Role = "premium", WordCount = 50 });

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/personalwords",
            new SaveWordRequest("mot_numero_51", Array.Empty<ExamplePairDto>()));

      
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        PersonalWord? savedWord = await response.Content.ReadFromJsonAsync<PersonalWord>();
        Assert.NotNull(savedWord);
        Assert.Equal("mot_numero_51", savedWord.Word);
    }

    [Fact]
    public async Task SaveWord_WhenWordIsDuplicate_ShouldReturnConflict()
    {
        // --- ARRANGE ---
        HttpClient client = CreateAuthenticatedClient();

        // add a test user to the database
        using (IServiceScope scope = _scopeFactory.CreateScope())
        {
            IMongoDatabase db = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();
            IMongoCollection<User> usersCollection = db.GetCollection<User>("users");

            User testUser = new User
            {
                AuthId = "test-auth-id",
                Role = "standard",
                WordCount = 0
            };
            await usersCollection.InsertOneAsync(testUser);
        }

        // --- ACT ---
        HttpResponseMessage firstResponse = await client.PostAsJsonAsync("/api/personalwords",
            new SaveWordRequest("mot_existant", Array.Empty<ExamplePairDto>()));
        //Console.WriteLine($"=== First POST === Status: {firstResponse.StatusCode}, Body: {firstBody}");
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        // --- ACT ---
        HttpResponseMessage secondResponse = await client.PostAsJsonAsync("/api/personalwords",
            new SaveWordRequest("mot_existant", Array.Empty<ExamplePairDto>()));
        //Console.WriteLine($"=== Second POST === Status: {secondResponse.StatusCode}, Body: {secondBody}");

        // --- ASSERT ---
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    [Fact]
    public async Task GetMyWords_ShouldReturnOnlyUserWords()
    {
        // --- ARRANGE ---
        HttpClient client = CreateAuthenticatedClient();

        using (IServiceScope scope = _scopeFactory.CreateScope())
        {
            IMongoDatabase db = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();
            IMongoCollection<User> users = db.GetCollection<User>("users");

            // add main user (test-auth-id)
            User userA = new User { AuthId = "test-auth-id", Role = "standard" };
            await users.InsertOneAsync(userA);

            // add another user to ensure isolation
            User userB = new User { AuthId = "another-user", Role = "standard" };
            await users.InsertOneAsync(userB);
        }

        // add words for test-auth-id user
        await client.PostAsJsonAsync("/api/personalwords", new SaveWordRequest("mot_A1", Array.Empty<ExamplePairDto>()));
        await client.PostAsJsonAsync("/api/personalwords", new SaveWordRequest("mot_A2", Array.Empty<ExamplePairDto>()));



        // --- ACT ---
        HttpResponseMessage response = await client.GetAsync("/api/personalwords");

        // --- ASSERT ---
        response.EnsureSuccessStatusCode();
        List<PersonalWord>? returnedWords = await response.Content.ReadFromJsonAsync<List<PersonalWord>>();

        Assert.NotNull(returnedWords);
        Assert.Equal(2, returnedWords.Count); // should only return the 2 words of userA
        Assert.All(returnedWords, w => Assert.StartsWith("mot_A", w.Word));
    }

    [Fact]
    public async Task DeleteWord_WhenUserOwnsTheWord_ShouldReturnNoContent()
    {
        // --- ARRANGE ---
        HttpClient client = CreateAuthenticatedClient();

        
        using (IServiceScope scope = _scopeFactory.CreateScope())
        {
            IMongoDatabase db = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();
            IMongoCollection<User> users = db.GetCollection<User>("users");

            User testUser = new User { AuthId = "test-auth-id", Role = "standard", WordCount = 0 };
            await users.InsertOneAsync(testUser);
        }


        HttpResponseMessage createResponse = await client.PostAsJsonAsync("/api/personalwords",
            new SaveWordRequest("mot_a_supprimer", Array.Empty<ExamplePairDto>()));
        createResponse.EnsureSuccessStatusCode();

        PersonalWord? createdWord = await createResponse.Content.ReadFromJsonAsync<PersonalWord>();
        Assert.NotNull(createdWord);
        Assert.False(string.IsNullOrWhiteSpace(createdWord.Id));

        using (IServiceScope scope = _scopeFactory.CreateScope())
        {
            IMongoDatabase db = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();
            IMongoCollection<PersonalWord> words = db.GetCollection<PersonalWord>("personalWords");
            Assert.Equal(1, await words.CountDocumentsAsync(w => w.Id == createdWord.Id));
        }

        // --- ACT ---
        HttpResponseMessage deleteResponse = await client.DeleteAsync($"/api/personalwords/{createdWord!.Id}");

        // --- ASSERT ---
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        
        // Verify the word is actually deleted from the database
        using (IServiceScope scope = _scopeFactory.CreateScope())
        {
            IMongoDatabase db = scope.ServiceProvider.GetRequiredService<IMongoDatabase>();
            IMongoCollection<PersonalWord> words = db.GetCollection<PersonalWord>("personalWords");
            long wordCountInDb = await words.CountDocumentsAsync(w => w.Id == createdWord.Id);
            Assert.Equal(0, wordCountInDb);
        }
    }
    
   

}
