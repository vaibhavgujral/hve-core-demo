<!-- markdownlint-disable-file -->
# Task Research: QuoteBoard Quote Search

Add search to QuoteBoard so users can find quotes by text or author through a new API endpoint. Matching is case-insensitive, results are capped, empty or too-short queries are rejected, and the change ships with unit tests.

## Task Implementation Requests

* Add a search API endpoint that matches quotes by text or author.
* Match case-insensitively.
* Apply a sensible cap on the number of results.
* Validate empty and too-short queries.
* Add unit tests.

## Scope and Success Criteria

* Scope: `QuoteProvider` service, `Program.cs` minimal API routing, and `QuoteProviderTests`. Out of scope: homepage search UI, persistence, fuzzy matching, pagination.
* Assumptions:
  * The quote store stays an in-memory static list (5 items).
  * "Author" means the text after the em-dash separator ` — `.
  * Response shape stays consistent with `/api/quotes` (a JSON array of strings).
* Success Criteria:
  * `GET /api/quotes/search?q=fowler` returns `["If it hurts, do it more often. — Martin Fowler"]`.
  * `GET /api/quotes/search?q=` and `q=a` return HTTP 400 with a ProblemDetails body.
  * Results never exceed the limit.
  * New unit tests pass along with the existing 3 tests (`dotnet test`).

## Outline

1. Current state of the codebase
2. Key constraints discovered
3. Alternatives evaluated
4. Selected approach and implementation details
5. Test plan
6. Potential next research

## Research Executed

### File Analysis

* [QuoteProvider.cs](../../src/QuoteBoard.Web/Services/QuoteProvider.cs)
  * Lines 5-12: quotes stored as `static readonly List<string>` in the format `"<text> — <author>"`.
  * Line 11: `"Blameless postmortems turn incidents into investments."` has no author and no separator.
  * Line 14: `GetAll()` returns `IReadOnlyList<string>`.
* [Program.cs](../../src/QuoteBoard.Web/Program.cs)
  * Line 4: `QuoteProvider` registered as singleton.
  * Lines 10-17: chaos middleware fails requests to `/` and any path where `StartsWithSegments("/api/quotes")` at `FAIL_RATE`. A route at `/api/quotes/search` inherits chaos behavior.
  * Line 21: `/api/quotes` is a minimal API returning the raw string list.
  * No validation, ProblemDetails, or error-handling middleware is configured.
* [QuoteProviderTests.cs](../../tests/QuoteBoard.Tests/QuoteProviderTests.cs)
  * xUnit 2.9.3, `_sut = new QuoteProvider()` field, expression-bodied `[Fact]` tests named `Method_Behavior[_Condition]`.
  * Tests target the service only; no `WebApplicationFactory` / `Microsoft.AspNetCore.Mvc.Testing` reference.
* [QuoteBoard.Tests.csproj](../../tests/QuoteBoard.Tests/QuoteBoard.Tests.csproj) and [QuoteBoard.Web.csproj](../../src/QuoteBoard.Web/QuoteBoard.Web.csproj)
  * Both target `net10.0` with `Nullable` and `ImplicitUsings` enabled. SDK installed: 10.0.404.

### Baseline

* `dotnet test` passes: 3/3.

### Project Conventions

* Minimal APIs in `Program.cs`, services under `Services/`, file-scoped namespaces, collection expressions.
* `bin/` and `obj/` are tracked in git and there is no `.gitignore`, so every build shows modified binaries.

## Key Discoveries

### Data shape

Quotes are single strings, so "author" exists only by convention. Searching the full string with `Contains(q, StringComparison.OrdinalIgnoreCase)` already covers both text and author. The author-less quote still matches on its text.

### Chaos middleware interaction

`/api/quotes/search` matches `StartsWithSegments("/api/quotes")`, so it fails randomly when `FAIL_RATE > 0`. This fits the demo's intent (all quote APIs are chaos targets) and needs no change. Mention it in the PR description.

### Validation placement

Two layers need to agree:

* The service owns the rule (min length, trimming) so unit tests cover it without HTTP.
* The endpoint turns invalid input into `400 Bad Request` instead of a 500 from an unhandled exception.

## Technical Scenarios

### Scenario: Search implementation strategy

**Requirements:**

* Case-insensitive match on text or author
* Result cap
* Validation testable without hosting

**Preferred Approach:** Add `Search(string? query, int limit = 10)` to `QuoteProvider`. Use full-string `OrdinalIgnoreCase` `Contains` on trimmed input. Validate with a static `QuoteProvider.TryValidateQuery` helper the endpoint calls, so it returns `ValidationProblem` without try/catch.

```text
src/QuoteBoard.Web/Services/QuoteProvider.cs   (modify: add constants, TryValidateQuery, Search)
src/QuoteBoard.Web/Program.cs                  (modify: map GET /api/quotes/search)
tests/QuoteBoard.Tests/QuoteProviderTests.cs   (modify: add search + validation tests)
```

```mermaid
flowchart LR
  C[GET /api/quotes/search?q=..&limit=..] --> M[Chaos middleware]
  M --> E[Endpoint]
  E -->|TryValidateQuery fails| B[400 ValidationProblem]
  E -->|valid| S[QuoteProvider.Search]
  S --> R[200 string array, max limit]
```

**Implementation Details:**

Service (proposed):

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

Endpoint (proposed):

```csharp
app.MapGet("/api/quotes/search", (string? q, int? limit, QuoteProvider quotes) =>
    QuoteProvider.TryValidateQuery(q, out var error)
        ? Results.Ok(quotes.Search(q, limit ?? QuoteProvider.DefaultLimit))
        : Results.ValidationProblem(new Dictionary<string, string[]> { ["q"] = [error!] }));
```

Decisions and rationale:

| Decision | Choice | Rationale |
| --- | --- | --- |
| Route | `GET /api/quotes/search?q=` | RESTful sub-resource. Inherits chaos middleware like other quote APIs. |
| Matching | Full string, `StringComparison.OrdinalIgnoreCase` | Covers text and author in one pass. Culture-safe and allocation-free compared with `ToLower()`. |
| Min length | 2 chars after trim | Rejects `""`, whitespace, and single letters that match nearly everything. |
| Limit | Default 10, clamped to 1..50 | Sensible cap that stays future-proof as the list grows. Clamping avoids extra 400 cases for out-of-range `limit`. |
| Invalid query | 400 `ValidationProblem` (RFC 9457 ProblemDetails) | Standard ASP.NET Core error shape. Never a 500. |
| No match | 200 `[]` | An empty result is not an error. |
| Response shape | `string[]` | Matches `/api/quotes`, and the homepage JS already consumes that shape. |

#### Considered Alternatives

* **Parse quotes into a `Quote(Text, Author)` record and search fields separately.** Cleaner model and enables `?author=` filtering, but it changes `GetAll()` and the `/api/quotes` response shape, which breaks the homepage JS and existing tests. Too much scope for this request. Rejected for now (see next research).
* **Throw `ArgumentException` from the endpoint and map it to 400 via exception-handling middleware.** Uses exceptions for control flow, and the app has no exception handler today, so this means extra infrastructure. Rejected.
* **Return 400 for `limit` outside the range.** Stricter, but adds validation surface without user value. Clamping chosen.
* **`ToLowerInvariant()` comparison or Regex.** Allocates more or risks injection and ReDoS. Rejected.
* **Integration tests with `WebApplicationFactory`.** Valuable for the 400 path, but needs a new `Microsoft.AspNetCore.Mvc.Testing` package and `public partial class Program`. The request asks for unit tests. Listed as optional follow-up.

## Test Plan (xUnit, in QuoteProviderTests.cs)

* `Search_MatchesText_CaseInsensitive`: `"HOPE"` returns the Google SRE quote.
* `Search_MatchesAuthor_CaseInsensitive`: `"fowler"` returns the Martin Fowler quote.
* `Search_TrimsWhitespace`: `"  dijkstra  "` returns one result.
* `Search_NoMatch_ReturnsEmpty`: `"kubernetes"` returns empty.
* `Search_RespectsLimit`: `[Theory]` over a term matching multiple quotes (for example `"it"`) with `limit: 1` returns exactly 1.
* `Search_ClampsLimit`: `limit: 0` and `limit: 1000` return within 1..`MaxLimit`.
* `Search_InvalidQuery_Throws`: `[Theory]` with `null`, `""`, `"   "`, `"a"` throws `ArgumentException`.
* `TryValidateQuery_ReturnsExpected`: `[Theory]` covering the valid and invalid cases and checking the error message.

Validation command: `cd hve-demo && dotnet test`.

## Potential Next Research

* Introduce a `Quote(Text, Author)` record with a versioned API to support field-specific search.
* Add `WebApplicationFactory` integration tests to assert the HTTP 400 ProblemDetails payload.
* Add a homepage search box that calls the new endpoint.
* Add a `.gitignore` for `bin/` and `obj/` (they are currently tracked and show noise on every build).
