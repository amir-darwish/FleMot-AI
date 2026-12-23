using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FleMot.Api.Features.Search;
using FleMot.Api.Features.Words;
using FleMot.Api.Infrastructure.Db;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FleMot.Api.Tests;

public class WordsTests(FleMotApiFactory factory) : IClassFixture<FleMotApiFactory>, IAsyncLifetime
{
    public Task InitializeAsync() => factory.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task SaveWord_ExistingEntry_SavesAndReturnsTheWord()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        Guid wordEntryId = await AddWordEntryAsync("maison");

        // Act
        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/words", new { wordEntryId });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        // Raw JSON, not SavedWordResponse: this checks the field names of the contract in docs/api-v1.md.
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        JsonElement root = json.RootElement;
        Guid savedWordId = root.GetProperty("id").GetGuid();
        Assert.Equal($"/api/v1/words/{savedWordId}", response.Headers.Location?.OriginalString);
        Assert.Equal("maison", root.GetProperty("word").GetString());
        Assert.Equal("fr", root.GetProperty("learningLanguage").GetString());
        Assert.Equal("en", root.GetProperty("translationLanguage").GetString());
        Assert.Equal(DateTimeKind.Utc, root.GetProperty("savedAt").GetDateTime().Kind);

        // The entry has 4 examples, and the standard plan sees 2.
        JsonElement examples = root.GetProperty("examples");
        Assert.Equal(2, examples.GetArrayLength());
        Assert.Equal("Text 1", examples[0].GetProperty("text").GetString());

        SavedWord savedWord = Assert.Single(await ReadSavedWordsAsync());
        Assert.Equal(savedWordId, savedWord.Id);
        Assert.Equal(wordEntryId, savedWord.WordEntryId);
    }

    private async Task<HttpClient> CreateRegisteredClientAsync()
    {
        HttpClient client = factory.CreateSignedInClient();
        // GET /me creates the user. Saving a word never does.
        (await client.GetAsync("/api/v1/me")).EnsureSuccessStatusCode();
        return client;
    }

    // Straight into the database: these tests are about saving, not about searching.
    private async Task<Guid> AddWordEntryAsync(string word)
    {
        List<GeneratedExample> examples = Enumerable.Range(1, 4)
            .Select(number => new GeneratedExample($"Text {number}", $"Translation {number}", $"Sense {number}"))
            .ToList();
        WordEntry entry = new WordEntry(word, "fr", "en", examples, "fake-model", 1);

        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        dbContext.WordEntries.Add(entry);
        await dbContext.SaveChangesAsync();
        return entry.Id;
    }

    private async Task<List<SavedWord>> ReadSavedWordsAsync()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await dbContext.SavedWords.ToListAsync();
    }
}
