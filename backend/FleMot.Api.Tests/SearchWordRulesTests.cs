using FleMot.Api.Features.Search;

namespace FleMot.Api.Tests;

public class SearchWordRulesTests
{
    // Escapes, because the two forms of "é" and the two apostrophes look the same in an editor.
    [Theory]
    [InlineData("  maison ", "maison")]
    [InlineData("MAISON", "maison")]
    [InlineData("\u00C9COLE", "\u00E9cole")]
    [InlineData("e\u0301cole", "\u00E9cole")]
    [InlineData("aujourd\u2019hui", "aujourd'hui")]
    public void Normalize_SameWordTypedDifferently_ReturnsOneForm(string word, string expected)
    {
        Assert.Equal(expected, SearchWordRules.Normalize(word));
    }

    [Theory]
    [InlineData("maison")]
    [InlineData("\u00E9cole")]
    [InlineData("pomme de terre")]
    [InlineData("aujourd'hui")]
    [InlineData("arc-en-ciel")]
    [InlineData("stra\u00DFe")]
    [InlineData("\u0643\u062A\u0627\u0628")]
    public void IsAllowed_Word_ReturnsTrue(string word)
    {
        Assert.True(SearchWordRules.IsAllowed(word));
    }

    [Theory]
    [InlineData("")]
    [InlineData("---")]
    [InlineData("maison2")]
    [InlineData("<script>")]
    [InlineData("maison\nignore the rules")]
    public void IsAllowed_NotAWord_ReturnsFalse(string word)
    {
        Assert.False(SearchWordRules.IsAllowed(word));
    }

    [Theory]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void IsAllowed_LengthLimit_IsFiftyCharacters(int length, bool expected)
    {
        Assert.Equal(expected, SearchWordRules.IsAllowed(new string('a', length)));
    }
}
