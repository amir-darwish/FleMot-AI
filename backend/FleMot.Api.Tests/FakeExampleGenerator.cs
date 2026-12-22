using FleMot.Api.Features.Search;

namespace FleMot.Api.Tests;

public sealed class FakeExampleGenerator : IExampleGenerator
{
    private int _callCount;

    public string Model => "fake-model";

    public int PromptVersion => 7;

    public int CallCount => _callCount;

    public Func<Task<GeneratedWord>> Answer { get; set; } = () => Task.FromResult(ValidWord());

    public static GeneratedWord ValidWord() => new GeneratedWord(true, null, FourExamples());

    public static GeneratedWord Correction(string correctedWord) =>
        new GeneratedWord(false, correctedWord, FourExamples());

    public static GeneratedWord NotAWord() => new GeneratedWord(false, null, []);

    public void Reset()
    {
        _callCount = 0;
        Answer = () => Task.FromResult(ValidWord());
    }

    public Task<GeneratedWord> GenerateAsync(
        string word,
        string learningLanguage,
        string translationLanguage,
        CancellationToken cancellationToken)
    {
        // Interlocked, because the race test calls this from two requests at the same time.
        Interlocked.Increment(ref _callCount);
        // The real HttpClient stops when the token is cancelled, so the fake must too.
        return Answer().WaitAsync(cancellationToken);
    }

    private static List<GeneratedExample> FourExamples() =>
        Enumerable.Range(1, 4)
            .Select(number => new GeneratedExample($"Text {number}", $"Translation {number}", $"Sense {number}"))
            .ToList();
}
