<!-- markdownlint-disable-file -->
# Implementation Review: QuoteBoard Quote Search

**Review Date**: 2026-12-16
**Related Plan**: ../plans/2026-12-16-quote-search-plan.instructions.md
**Changes Log**: ../changes/2026-12-16-quote-search-changes.md
**Research**: ../research/2026-12-16-quote-search-research.md

## Verdict

✅ Complete. All plan steps are done, every success criterion was verified independently, and no critical or major findings were raised.

## Severity Counts

| Severity | Count |
| --- | --- |
| Critical | 0 |
| Major | 0 |
| Minor | 3 |
| Info | 2 |

## Validation Performed

* `dotnet test`: 21/21 passed (3 existing, 18 new cases). Build clean.
* Smoke check with `FAIL_RATE` unset:
  * `?q=fowler` and `?q=FOWLER` returned 200 with the Fowler quote.
  * `?q=` and `?q=a` returned 400 `application/problem+json` with `errors.q`.
  * `?q=it&limit=1` and `?q=it&limit=-5` returned 200 with one result (clamped).
  * `?q=kubernetes` returned 200 `[]`.
  * `?q=it&limit=abc` returned 400 with an empty body (see RV-04).

## Plan Compliance

| Item | Status | Evidence |
| --- | --- | --- |
| Step 1.1 constants and `TryValidateQuery` | ✅ | QuoteProvider.cs lines 14-25 match details verbatim |
| Step 1.2 `Search` | ✅ | QuoteProvider.cs lines 29-38 |
| Step 2.1 endpoint | ✅ | Program.cs lines 23-26 |
| Step 3.1 tests | ✅ | QuoteProviderTests.cs lines 29-80; all 8 planned tests present |
| DD-01 / DD-02 deviations | ✅ | `Search_RespectsLimit` is a `[Fact]`; `ParamName` asserted |
| Chaos middleware unchanged | ✅ | Program.cs line 13 still covers `/api/quotes/*` |

## Findings

### RV-01 (Minor): Upper-bound clamp is not actually verified

`Search_ClampsLimit(1000)` asserts `InRange(count, 1, MaxLimit)`, but only 3 quotes match `"it"`, so the test passes whether or not `Math.Clamp` applies the upper bound. Only the lower bound (`limit: 0`) is proven. Fixing this requires either more seed data or exposing the clamp (for example an `internal static int ClampLimit(int)` tested directly).

### RV-02 (Minor): Error messages are not asserted

The research test plan says `TryValidateQuery_ReturnsExpected` should check the error message. The test only checks `error is null` against the expected bool, so the "empty" and "too short" messages (which reach API clients through `errors.q`) are not covered.

### RV-03 (Minor): Negative limit not covered by tests

`limit: -5` clamps to 1 at runtime (verified in the smoke check), but no test case covers a negative value. Adding `[InlineData(-5)]` to `Search_ClampsLimit` would lock this in.

### RV-04 (Info): Non-numeric `limit` returns a bare 400

`?limit=abc` fails minimal API binding and returns 400 with no ProblemDetails body. This is outside the plan's scope and is not a 500, so it meets the "never 500" objective. Calling `builder.Services.AddProblemDetails()` would give it a consistent body. Candidate for WI-01 integration tests.

### RV-05 (Info): Validation runs twice per valid request

The endpoint calls `TryValidateQuery`, then `Search` validates again. The cost is negligible and the design keeps `Search` safe for other callers. No action needed.

## Follow-Up Work

* Address RV-01 through RV-03 with small test-only edits (low effort).
* Carry forward planning log items WI-01 to WI-04. WI-01 (integration tests) would also cover RV-04.
