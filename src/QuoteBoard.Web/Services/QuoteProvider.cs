namespace QuoteBoard.Web.Services;

public class QuoteProvider
{
    private static readonly List<string> Quotes =
    [
        "You build it, you run it. — Werner Vogels",
        "If it hurts, do it more often. — Martin Fowler",
        "Hope is not a strategy. — Google SRE",
        "Simplicity is a prerequisite for reliability. — Edsger Dijkstra",
        "Blameless postmortems turn incidents into investments."
    ];

    public const int MinQueryLength = 2;
    public const int DefaultLimit = 10;
    public const int MaxLimit = 50;

    public static bool TryValidateQuery(string? query, out string? error)
    {
        var trimmed = query?.Trim();
        error = string.IsNullOrEmpty(trimmed) ? "Query must not be empty."
              : trimmed.Length < MinQueryLength ? $"Query must be at least {MinQueryLength} characters."
              : null;
        return error is null;
    }

    public IReadOnlyList<string> GetAll() => Quotes;

    public IReadOnlyList<string> Search(string? query, int limit = DefaultLimit)
    {
        if (!TryValidateQuery(query, out var error))
            throw new ArgumentException(error, nameof(query));
        var term = query!.Trim();
        var take = Math.Clamp(limit, 1, MaxLimit);
        return Quotes.Where(x => x.Contains(term, StringComparison.OrdinalIgnoreCase))
                     .Take(take)
                     .ToList();
    }

    public string GetDailyQuote(DateOnly date) =>
        Quotes[date.DayNumber % Quotes.Count];
}
