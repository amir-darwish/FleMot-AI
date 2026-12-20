namespace FleMot.Api.Features.Users;

// In memory, not in the database: a restart gives each user at most one more day of searches.
// It must move to a table before a second API instance runs, because each instance would count alone (ADR 0005).
public sealed class DailySearchCounter(TimeProvider timeProvider)
{
    // One instance serves every request at the same time, and these collections are not thread-safe.
    private readonly Lock _gate = new Lock();
    private readonly Dictionary<Guid, HashSet<SearchedWord>> _wordsByUser = [];
    private DateOnly _day;

    public void Record(Guid userId, string word, string learningLanguage, string translationLanguage)
    {
        lock (_gate)
        {
            ClearIfDayChanged();
            
            if (!_wordsByUser.TryGetValue(userId, out HashSet<SearchedWord>? words))
            {
                words = [];
                _wordsByUser.Add(userId, words);
            }
            words.Add(new SearchedWord(word, learningLanguage, translationLanguage));
        }
    }

    // True when the word is already counted today, or when the user still has room for a new word.
    // A null limit means no limit.
    public bool IsAllowed(Guid userId, string word, string learningLanguage, string translationLanguage, int? dailyLimit)
    {
        lock (_gate)
        {
            if (dailyLimit is null)
            {
                return true;
            }

            ClearIfDayChanged();

            if (!_wordsByUser.TryGetValue(userId, out HashSet<SearchedWord>? words))
            {
                return true;
            }

            if (words.Contains(new SearchedWord(word, learningLanguage, translationLanguage)))
            {
                return true;
            }

            return words.Count < dailyLimit;
        }
    }

    public TimeSpan TimeUntilNextDay()
    {
        DateTimeOffset now = timeProvider.GetUtcNow();
        DateTimeOffset nextDay = new DateTimeOffset(now.UtcDateTime.Date.AddDays(1), TimeSpan.Zero);
        return nextDay - now;
    }

    public int CountToday(Guid userId)
    {
        lock (_gate)
        {
            ClearIfDayChanged();
            return _wordsByUser.TryGetValue(userId, out HashSet<SearchedWord>? words) ? words.Count : 0;
        }
    }

    private void ClearIfDayChanged()
    {
        DateOnly today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        if (today != _day)
        {
            _wordsByUser.Clear();
            _day = today;
        }
    }

    private sealed record SearchedWord(string Word, string LearningLanguage, string TranslationLanguage);
}
