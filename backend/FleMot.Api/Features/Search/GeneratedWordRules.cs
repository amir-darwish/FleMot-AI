namespace FleMot.Api.Features.Search;

public static class GeneratedWordRules
{
    public const int ExampleCount = 4;

    // False means the generator failed (503). An invalid word with no correction is a correct answer, not a failure.
    public static bool IsComplete(GeneratedWord generatedWord)
    {
        if (!generatedWord.IsValidWord && generatedWord.CorrectedWord is null)
        {
            return true;
        }

        if (ExampleCount != generatedWord.Examples.Count)
        {
            return false;
        }

        foreach (GeneratedExample example in generatedWord.Examples)
        {
            if (string.IsNullOrWhiteSpace(example.Text)
                || string.IsNullOrWhiteSpace(example.Translation)
                || string.IsNullOrWhiteSpace(example.Sense))
            {
                return false;
            }
        }

        return true;
    }
}
