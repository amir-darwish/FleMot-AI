using FleMot.Api.Shared.Errors;
using FleMot.Api.Shared.Persistence;

using Microsoft.Extensions.Options;

namespace FleMot.Api.Features.Users;

public sealed class UserService(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IOptions<LanguageOptions> languageOptions,
    IOptions<PlanLimitsOptions> planLimitsOptions)
{
    public async Task<MeResponse> GetOrCreateAsync(string firebaseUid, CancellationToken cancellationToken)
    {
        User user = await GetOrCreateUserAsync(firebaseUid, cancellationToken);
        return ToResponse(user);
    }

    public async Task<MeResponse> UpdateLanguagesAsync(
        string firebaseUid,
        UpdateLanguagesRequest request,
        CancellationToken cancellationToken)
    {
        User? user = await userRepository.FindByFirebaseUidAsync(firebaseUid, cancellationToken);
        if (user is null)
        {
            throw new UserNotRegisteredException();
        }

        LanguageRules.Validate(request.LearningLanguage, request.TranslationLanguage, languageOptions.Value);

        user.ChangeLanguages(request.LearningLanguage, request.TranslationLanguage);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ToResponse(user);
    }

    private async Task<User> GetOrCreateUserAsync(string firebaseUid, CancellationToken cancellationToken)
    {
        User? user = await userRepository.FindByFirebaseUidAsync(firebaseUid, cancellationToken);
        if (user is not null)
        {
            return user;
        }
        LanguageOptions languages = languageOptions.Value;
        user = new User(firebaseUid, languages.DefaultLearningLanguage, languages.DefaultTranslationLanguage);
        
        userRepository.Add(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return user;
    }

    private MeResponse ToResponse(User user)
    {
        PlanLimit limits = planLimitsOptions.Value.For(user.Plan);

        // Saved words come in Sprint 7 and the search count in Sprint 6. Zero keeps the JSON shape stable until then.
        UsageResponse usage = new UsageResponse(SavedWords: 0, SearchesToday: 0);

        return new MeResponse(
            user.Id,
            user.Plan.ToString().ToLowerInvariant(),
            user.LearningLanguage,
            user.TranslationLanguage,
            new LimitsResponse(limits.MaxSavedWords, limits.ExamplesPerWord, limits.SearchesPerDay),
            usage,
            user.CreatedAt);
    }
}
