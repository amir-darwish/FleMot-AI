using FleMot.Api.Features.Search;

namespace FleMot.Api.Tests;

public class GeneratedWordRulesTests
{
    private static readonly GeneratedExample Example =
        new GeneratedExample("La maison est grande.", "The house is big.", "house");

    [Fact]
    public void IsComplete_ValidWordWithFourExamples_ReturnsTrue()
    {
        GeneratedWord word = new GeneratedWord(true, null, [Example, Example, Example, Example]);

        Assert.True(GeneratedWordRules.IsComplete(word));
    }

    [Fact]
    public void IsComplete_CorrectedWordWithFourExamples_ReturnsTrue()
    {
        GeneratedWord word = new GeneratedWord(false, "maison", [Example, Example, Example, Example]);

        Assert.True(GeneratedWordRules.IsComplete(word));
    }

    [Fact]
    public void IsComplete_InvalidWordWithoutCorrection_ReturnsTrue()
    {
        GeneratedWord word = new GeneratedWord(false, null, []);

        Assert.True(GeneratedWordRules.IsComplete(word));
    }

    [Theory]
    [InlineData(true, null)]
    [InlineData(false, "maison")]
    public void IsComplete_MissingExample_ReturnsFalse(bool isValidWord, string? correctedWord)
    {
        GeneratedWord word = new GeneratedWord(isValidWord, correctedWord, [Example, Example, Example]);

        Assert.False(GeneratedWordRules.IsComplete(word));
    }

    [Theory]
    [InlineData("", "The house is big.", "house")]
    [InlineData("La maison est grande.", " ", "house")]
    [InlineData("La maison est grande.", "The house is big.", "")]
    public void IsComplete_EmptyField_ReturnsFalse(string text, string translation, string sense)
    {
        GeneratedExample incomplete = new GeneratedExample(text, translation, sense);
        GeneratedWord word = new GeneratedWord(true, null, [Example, Example, Example, incomplete]);

        Assert.False(GeneratedWordRules.IsComplete(word));
    }
}
