using System.Security.Claims;

using FleMot.Api.Models.DTOs;
using FleMot.Api.Models.Entites;

namespace FleMot.Api.Services;

public class WordSearchService : IWordSearchService
{
    private readonly IUserService _userService;
    private readonly IGeminiService _geminiService;

    public WordSearchService(IUserService userService, IGeminiService geminiService)
    {
        _userService = userService;
        _geminiService = geminiService;
    }

    public async Task<ExamplePairDto[]> SearchAsync(string word, ClaimsPrincipal userPrincipal)
    {

        User user = await _userService.RegisterOrGetUserAsync(userPrincipal, null);

        int exampleCount = user.Role.Equals("premium", StringComparison.OrdinalIgnoreCase) ? 4 : 2;
        ExamplePairDto[] examples = await _geminiService.GetExamplesAsync(word, exampleCount, user.OriginalLanguage);
        return examples;
    }
}