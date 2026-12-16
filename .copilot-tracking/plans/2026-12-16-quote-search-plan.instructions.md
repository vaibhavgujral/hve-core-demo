---
applyTo: '.copilot-tracking/changes/2026-12-16-quote-search-changes.md'
---
<!-- markdownlint-disable-file -->
# Implementation Plan: QuoteBoard Quote Search

## Overview

Add a `GET /api/quotes/search` endpoint backed by a validated, case-insensitive, result-capped `QuoteProvider.Search` method, with xUnit coverage.

## Objectives

### User Requirements

* Search quotes by text or author through a new API endpoint. Source: research "Task Implementation Requests".
* Match case-insensitively. Source: research.
* Cap the number of results. Source: research.
* Reject empty and too-short queries. Source: research.
* Add unit tests. Source: research.

### Derived Objectives

* Invalid queries return HTTP 400 ProblemDetails, never 500. Derived from: no exception handler exists in `Program.cs`.
* Response shape stays `string[]`. Derived from: consistency with `/api/quotes` and the homepage JS.

## Context Summary

### Project Files

* src/QuoteBoard.Web/Services/QuoteProvider.cs - in-memory `List<string>` quote store (lines 5-12), `GetAll()` (line 14).
* src/QuoteBoard.Web/Program.cs - minimal APIs; chaos middleware (lines 10-17) covers `/api/quotes/*`; `/api/quotes` mapped at line 21.
* tests/QuoteBoard.Tests/QuoteProviderTests.cs - xUnit, `_sut` field, `Method_Behavior[_Condition]` naming, 3 passing tests.

### References

* .copilot-tracking/research/2026-12-16-quote-search-research.md - selected approach, decisions table, test plan.

## Implementation Checklist

### [x] Implementation Phase 1: Service search and validation

<!-- parallelizable: false -->

* [x] Step 1.1: Add search constants and `TryValidateQuery` to `QuoteProvider`
  * Details: .copilot-tracking/details/2026-12-16-quote-search-details.md (Lines 12-37)
* [x] Step 1.2: Add `Search(string? query, int limit = DefaultLimit)` to `QuoteProvider`
  * Details: .copilot-tracking/details/2026-12-16-quote-search-details.md (Lines 39-60)
* [x] Step 1.3: Validate phase changes
  * Run `dotnet build` from `hve-demo/`

### [x] Implementation Phase 2: API endpoint

<!-- parallelizable: false -->

* [x] Step 2.1: Map `GET /api/quotes/search` in `Program.cs`
  * Details: .copilot-tracking/details/2026-12-16-quote-search-details.md (Lines 66-85)
* [x] Step 2.2: Validate phase changes
  * Run `dotnet build` from `hve-demo/`

### [x] Implementation Phase 3: Unit tests

<!-- parallelizable: true -->

* [x] Step 3.1: Add search and validation tests to `QuoteProviderTests`
  * Details: .copilot-tracking/details/2026-12-16-quote-search-details.md (Lines 91-112)
* [x] Step 3.2: Validate phase changes
  * Run `dotnet test` from `hve-demo/`

### [x] Implementation Phase 4: Final validation

<!-- parallelizable: false -->

* [x] Step 4.1: Run full validation
  * `dotnet build` and `dotnet test` from `hve-demo/` (expect 3 existing tests plus the new ones to pass)
* [x] Step 4.2: Manual endpoint smoke check
  * `dotnet run --project src/QuoteBoard.Web` with `FAIL_RATE` unset, then curl `?q=fowler` (200, one result), `?q=` and `?q=a` (400 ProblemDetails), `?q=it&limit=1` (one result)
* [x] Step 4.3: Fix minor issues
  * Iterate on build or test failures, then re-run
* [x] Step 4.4: Report blocking issues
  * Document anything that needs more research; do not attempt large fixes inline

## Planning Log

See .copilot-tracking/plans/logs/2026-12-16-quote-search-log.md for discrepancies, deferred items, and follow-up work.

## Dependencies

* .NET SDK 10.0.404 (installed), xUnit 2.9.3 (already referenced). No new packages.

## Success Criteria

* `GET /api/quotes/search?q=fowler` returns `["If it hurts, do it more often. — Martin Fowler"]`. Traces to: research success criteria.
* `q=` and `q=a` return 400 with a ProblemDetails body. Traces to: validation requirement.
* Results never exceed the clamped limit (1..50, default 10). Traces to: cap requirement.
* `dotnet test` passes all existing and new tests. Traces to: unit test requirement.
