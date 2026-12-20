using FleMot.Api.Shared.Errors;
using FleMot.Api.Shared.Persistence;

using Microsoft.Extensions.Options;

namespace FleMot.Api.Features.Users;

public sealed class UserService(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IOptions<LanguageOptions> languageOptions,
    IOptions<PlanLimitsOptions> planLimitsOptions,
    DailySearchCounter searchCounter)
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

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return user;
        }
        catch (UserAlreadyExistsException)
        {
            // Another first request created the user after our read, so its row is the real one.
            return await userRepository.FindByFirebaseUidAsync(firebaseUid, cancellationToken)
                ?? throw new InvalidOperationException("The user exists according to the unique index but was not found.");
        }
    }

    private MeResponse ToResponse(User user)
    {
        PlanLimit limits = planLimitsOptions.Value.For(user.Plan);

        // Saved words come in Sprint 7. Zero keeps the JSON shape stable until then.
        UsageResponse usage = new UsageResponse(SavedWords: 0, SearchesToday: searchCounter.CountToday(user.Id));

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
