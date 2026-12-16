<!-- markdownlint-disable-file -->
# Release Changes: QuoteBoard Quote Search

**Related Plan**: 2026-12-16-quote-search-plan.instructions.md
**Implementation Date**: 2026-12-16

## Summary

Added `GET /api/quotes/search` backed by a validated, case-insensitive, result-capped `QuoteProvider.Search`, with xUnit coverage.

## Changes

### Added

* None (no new files outside tracking artifacts)

### Modified

* src/QuoteBoard.Web/Services/QuoteProvider.cs - added `MinQueryLength`, `DefaultLimit`, `MaxLimit`, `TryValidateQuery`, and `Search`
* src/QuoteBoard.Web/Program.cs - mapped `GET /api/quotes/search` (400 ValidationProblem on invalid `q`)
* tests/QuoteBoard.Tests/QuoteProviderTests.cs - added 8 search and validation tests (18 test cases)

### Removed

* None

## Additional or Deviating Changes

* `TryValidateQuery_ReturnsExpected` adds cases ` a ` (whitespace-padded short query) and ` fowler ` beyond the minimum to cover trimming before the length check.
* `bin/` and `obj/` outputs changed from the build. These are tracked in git and are not part of the change.

## Release Summary

* Validation: `dotnet build` passed with 0 warnings and 0 errors. `dotnet test` passed 21 of 21 tests (3 existing).
* Smoke check (`FAIL_RATE` unset): `?q=fowler` returned 200 with the Fowler quote. `?q=` and `?q=a` returned 400 `application/problem+json` with `errors.q`. `?q=it&limit=1` returned 200 with one result.
* The chaos middleware still covers the new route through `StartsWithSegments("/api/quotes")`, which is intended.
