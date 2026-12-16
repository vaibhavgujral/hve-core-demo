<!-- markdownlint-disable-file -->
# Planning Log: QuoteBoard Quote Search

## Discrepancy Log

### Unaddressed Research Items

* None. Every research requirement maps to a plan step.

### Plan Deviations from Research

* DD-01: The research named `Search_RespectsLimit` as a `[Theory]`, but it has only one case, so the plan makes it a `[Fact]`. The limit-range cases live in `Search_ClampsLimit`.
* DD-02: The plan adds an `ArgumentException.ParamName` assertion that the research did not list. It locks in the `nameof(query)` contract.

## Implementation Paths Considered

* Selected: a service-owned `TryValidateQuery` plus endpoint `ValidationProblem` (see the research decisions table).
* Rejected: a `Quote(Text, Author)` record, exception-to-400 middleware, 400 for an out-of-range `limit`, `ToLowerInvariant`/Regex matching. See the research "Considered Alternatives" section.

## Suggested Follow-On Work

* WI-01: `WebApplicationFactory` integration tests for the 400 ProblemDetails payload (medium). Needs `Microsoft.AspNetCore.Mvc.Testing` and `public partial class Program`.
* WI-02: Homepage search box that calls `/api/quotes/search` (low).
* WI-03: `Quote(Text, Author)` record with field-specific search behind a versioned API (low).
* WI-04: Add a `.gitignore` for `bin/` and `obj/` (low).
* Note for the PR description: `/api/quotes/search` is subject to `FAIL_RATE` chaos by design.
