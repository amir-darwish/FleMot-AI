using FleMot.Api.Features.Search;
using FleMot.Api.Features.Users;
using FleMot.Api.Shared.Errors;
using FleMot.Api.Shared.Persistence;

using Microsoft.Extensions.Options;

namespace FleMot.Api.Features.Words;

public sealed class SavedWordService(
    IUserRepository userRepository,
    IWordEntryRepository wordEntryRepository,
    ISavedWordRepository savedWordRepository,
    IUnitOfWork unitOfWork,
    IOptions<PlanLimitsOptions> planLimitsOptions)
{
    public async Task<SavedWordResponse> SaveAsync(
        string firebaseUid,
        Guid wordEntryId,
        CancellationToken cancellationToken)
    {
        User user = await userRepository.FindByFirebaseUidAsync(firebaseUid, cancellationToken) ?? throw new UserNotRegisteredException();
        WordEntry wordEntry = await wordEntryRepository.FindByIdAsync(wordEntryId, cancellationToken) ?? throw new WordEntryNotFoundException();

        SavedWord newSavedWord = new(user.Id, wordEntryId);
        savedWordRepository.Add(newSavedWord);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResponse(newSavedWord, wordEntry, user);
    }

    public async Task<SavedWordListResponse> ListAsync(
        string firebaseUid,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        User user = await userRepository.FindByFirebaseUidAsync(firebaseUid, cancellationToken)
            ?? throw new UserNotRegisteredException();

        List<SavedWord> savedWords = await savedWordRepository.ListPageAsync(user.Id, page, pageSize, cancellationToken);
        int totalCount = await savedWordRepository.CountAsync(user.Id, cancellationToken);

        List<SavedWordResponse> items = savedWords
            .Select(savedWord => ToResponse(savedWord, savedWord.WordEntry, user))
            .ToList();
        return new SavedWordListResponse(items, page, pageSize, totalCount);
    }

    public async Task DeleteAsync(string firebaseUid, Guid savedWordId, CancellationToken cancellationToken)
    {
        User user = await userRepository.FindByFirebaseUidAsync(firebaseUid, cancellationToken)
            ?? throw new UserNotRegisteredException();
        SavedWord savedWord = await savedWordRepository.FindAsync(savedWordId, user.Id, cancellationToken)
            ?? throw new SavedWordNotFoundException();

        savedWordRepository.Remove(savedWord);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private SavedWordResponse ToResponse(SavedWord savedWord, WordEntry entry, User user) =>
        new(
            savedWord.Id,
            savedWord.SavedAt,
            entry.Word,
            entry.LearningLanguage,
            entry.TranslationLanguage,
            ExampleResponse.FromEntry(entry, planLimitsOptions.Value.For(user.Plan).ExamplesPerWord));
}