<!-- markdownlint-disable-file -->
# Implementation Details: QuoteBoard Quote Search

## Context Reference

Sources: .copilot-tracking/research/2026-12-16-quote-search-research.md (Technical Scenarios, Test Plan).

## Implementation Phase 1: Service search and validation

<!-- parallelizable: false -->

### Step 1.1: Add search constants and `TryValidateQuery` to `QuoteProvider`

Add these public members to `QuoteProvider`, after the `Quotes` field:

```csharp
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
```

Files:
* src/QuoteBoard.Web/Services/QuoteProvider.cs - add constants and static validator

Success criteria:
* `null`, `""`, and `"   "` produce "Query must not be empty."; `"a"` produces the min-length message; `"ab"` returns true.

Dependencies: none

### Step 1.2: Add `Search` to `QuoteProvider`

```csharp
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
```

Files:
* src/QuoteBoard.Web/Services/QuoteProvider.cs - add `Search` after `GetAll()`

Success criteria:
* Full-string `OrdinalIgnoreCase` match covers text and author; no match returns an empty list; limit is clamped to 1..50.

Dependencies: Step 1.1

## Implementation Phase 2: API endpoint

<!-- parallelizable: false -->

### Step 2.1: Map `GET /api/quotes/search`

Insert directly after the existing `/api/quotes` mapping (Program.cs line 21):

```csharp
app.MapGet("/api/quotes/search", (string? q, int? limit, QuoteProvider quotes) =>
    QuoteProvider.TryValidateQuery(q, out var error)
        ? Results.Ok(quotes.Search(q, limit ?? QuoteProvider.DefaultLimit))
        : Results.ValidationProblem(new Dictionary<string, string[]> { ["q"] = [error!] }));
```

The route inherits the chaos middleware through `StartsWithSegments("/api/quotes")`, which is intended. Leave the middleware unchanged.

Files:
* src/QuoteBoard.Web/Program.cs - add one endpoint mapping

Success criteria:
* Valid query returns 200 `string[]`; invalid query returns 400 `application/problem+json` with an `errors.q` entry.

Dependencies: Phase 1

## Implementation Phase 3: Unit tests

<!-- parallelizable: true -->

### Step 3.1: Add tests to `QuoteProviderTests`

Follow the existing style: `_sut` field, `Method_Behavior[_Condition]` names, expression-bodied where it fits.

| Test | Input | Expected |
| --- | --- | --- |
| `Search_MatchesText_CaseInsensitive` | `"HOPE"` | Single result containing "Hope is not a strategy." |
| `Search_MatchesAuthor_CaseInsensitive` | `"fowler"` | Single result, the Martin Fowler quote |
| `Search_TrimsWhitespace` | `"  dijkstra  "` | Single result |
| `Search_NoMatch_ReturnsEmpty` | `"kubernetes"` | Empty |
| `Search_RespectsLimit` | `"it"`, `limit: 1` | Exactly 1 (the term matches 3 quotes) |
| `Search_ClampsLimit` (`[Theory]`) | `"it"` with `limit` 0 and 1000 | Count is between 1 and `MaxLimit`; for 0 the count is 1 |
| `Search_InvalidQuery_Throws` (`[Theory]`) | `null`, `""`, `"   "`, `"a"` | `ArgumentException` with `ParamName == "query"` |
| `TryValidateQuery_ReturnsExpected` (`[Theory]`) | valid and invalid cases | Correct bool; error is null when valid, non-null when invalid |

Files:
* tests/QuoteBoard.Tests/QuoteProviderTests.cs - add the tests above

Success criteria:
* All new tests pass, and the 3 existing tests still pass.

Dependencies: Phase 1 (Phase 2 not required)

## Implementation Phase 4: Final validation

<!-- parallelizable: false -->

### Step 4.1: Validate

Commands (from `hve-demo/`):
* `dotnet build`
* `dotnet test`
* Smoke check: `dotnet run --project src/QuoteBoard.Web`, then curl the four success-criteria URLs with `FAIL_RATE` unset

Expect modified `bin/` and `obj/` files. They are tracked in git and are not part of the change.

## Dependencies

* .NET SDK 10.0.404, xUnit 2.9.3

## Success Criteria

* All plan success criteria met, and `dotnet test` is green.
