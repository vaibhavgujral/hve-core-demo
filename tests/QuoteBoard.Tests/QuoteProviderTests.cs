using QuoteBoard.Web.Services;
using Xunit;

namespace QuoteBoard.Tests;

public class QuoteProviderTests
{
    private readonly QuoteProvider _sut = new();

    [Fact]
    public void GetAll_ReturnsAtLeastFiveQuotes() =>
        Assert.True(_sut.GetAll().Count >= 5);

    [Fact]
    public void GetDailyQuote_IsDeterministicForSameDate()
    {
        var date = new DateOnly(2026, 8, 13);
        Assert.Equal(_sut.GetDailyQuote(date), _sut.GetDailyQuote(date));
    }

    [Fact]
    public void GetDailyQuote_NeverThrows_ForAnyDate()
    {
        for (var d = 0; d < 3650; d += 37)
            Assert.False(string.IsNullOrEmpty(
                _sut.GetDailyQuote(DateOnly.FromDayNumber(730000 + d))));
    }

    [Fact]
    public void Search_MatchesText_CaseInsensitive() =>
        Assert.Contains("Hope is not a strategy.", Assert.Single(_sut.Search("HOPE")));

    [Fact]
    public void Search_MatchesAuthor_CaseInsensitive() =>
        Assert.Equal("If it hurts, do it more often. — Martin Fowler", Assert.Single(_sut.Search("fowler")));

    [Fact]
    public void Search_TrimsWhitespace() =>
        Assert.Single(_sut.Search("  dijkstra  "));

    [Fact]
    public void Search_NoMatch_ReturnsEmpty() =>
        Assert.Empty(_sut.Search("kubernetes"));

    [Fact]
    public void Search_RespectsLimit() =>
        Assert.Single(_sut.Search("it", limit: 1));

    [Theory]
    [InlineData(0)]
    [InlineData(1000)]
    public void Search_ClampsLimit(int limit)
    {
        var count = _sut.Search("it", limit).Count;
        Assert.InRange(count, 1, QuoteProvider.MaxLimit);
        if (limit == 0)
            Assert.Equal(1, count);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a")]
    public void Search_InvalidQuery_Throws(string? query) =>
        Assert.Equal("query", Assert.Throws<ArgumentException>(() => _sut.Search(query)).ParamName);

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("a", false)]
    [InlineData(" a ", false)]
    [InlineData("ab", true)]
    [InlineData(" fowler ", true)]
    public void TryValidateQuery_ReturnsExpected(string? query, bool expected)
    {
        Assert.Equal(expected, QuoteProvider.TryValidateQuery(query, out var error));
        Assert.Equal(expected, error is null);
    }
}
