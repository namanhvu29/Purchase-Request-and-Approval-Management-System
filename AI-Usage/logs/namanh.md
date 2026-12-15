# AI Usage Evidence — Vũ Nam Anh (Backend)

This log was reconstructed on 12/12/2026 from the available conversation and Git history. Quoted prompts below were originally written in Vietnamese and have been translated into English for course submission consistency. Where the original issue text, full AI response, or command output is unavailable, the entry explicitly states so. Do not treat these summaries as a complete transcript. No password, token, signing key, or connection string is recorded here.

## 1. Tool and Scope

| Tool | Model | Use | Period |
| --- | --- | --- | --- |
| ChatGPT / Codex (API workspace) | GPT-6 in this session; model used in earlier sessions is not independently verifiable | Plan and implement backend issues #1 and #3 (and subsequent backend issues #4–#6); explain and review the results | 08–13/12/2026 |

## 2. Prompt Log

### N-01 — 08–09/12/2026 — Issue #1: Authentication and Role Policies

- **Prompts from the conversation (translated from Vietnamese):**
  > Implement issue #1, and create a separate branch for it.

  > Explain what you have done.

  > Now I want to verify everything you built myself — how should I check it?
- **Context:** Project brief, repository documents, and issue #1. The issue's full text and complete AI response are not retained in this log.
- **AI-assisted output evidenced by Git:** ASP.NET Core API scaffold, JWT login, five role policies, `/api/auth/me`, an administrator access-check endpoint, health/OpenAPI endpoints, local demo-account configuration, and API documentation. The work was committed on a separate branch and merged through PR #22.
- **Human review and verification evidenced in the conversation:** Nam Anh ran the API and received HTTP 200 from `/health` and `/openapi/v1.json`. A login using a placeholder password returned 401; a subsequent login using the configured demo password returned 200 and a bearer token. The token itself is deliberately omitted. The earlier log records a successful .NET build and five-role HTTP checks; their raw output is unavailable here, so those are prior recorded claims rather than newly rerun checks.
- **Evaluation:** The API met the issue's authentication foundation. Nam Anh checked behavior locally and requested explanations and test instructions. The request and approval flow was addressed later in issue #3.
- **Commits / PR:** `f449861` (API), `b96d186` (contract), merge `1e2c49c` (PR #22).

### N-02 — 09/12/2026 — Issue #1: Build Environment and Manual Login Check

- **Prompts from the conversation (translated from Vietnamese):**
  > What does the build output above mean?

  > Now I want to stop the testing process — what should I do?
- **Context:** Nam Anh's terminal showed `NETSDK1045`: the installed .NET SDK 8 could not build a project targeting .NET 10. Later terminal output showed the API running and the HTTP checks described in N-01.
- **AI output:** Explained what `dotnet build` checks, why SDK 10 is needed, and how to stop the locally running process after verification. The full replies are not retained here.
- **Evaluation and human verification:** Nam Anh supplied actual terminal results, distinguishing the SDK mismatch from an API defect. The 200/401/200 HTTP responses support the local endpoint assessment. This entry does not claim a successful build on the SDK 8 installation.
- **Commit / PR:** No separate commit; same issue #1 implementation as N-01.

### N-03 — 11–12/12/2026 — Issue #3: Request and Need-Approval Flow

- **Prompts from the conversation (translated from Vietnamese):**
  > Analyze the tasks in issue #3.

  > Create a very detailed execution plan for issue #3 for me.

  > Implement issue #3 following the plan you proposed.
- **Context:** Project brief, API contract, existing issue #1 authentication, and issue #3. The full AI analysis/plan and original issue text are not retained here.
- **AI-assisted output evidenced by Git:** Request persistence with EF Core and an initial migration; endpoints for request creation, editing, line items, submission, return, rejection, need approval, history, and listing; authorization and version checks; integration tests and updated API/workflow documentation. The work was merged through PR #24.
- **Evaluation and human verification:** Commit `7568f62` includes API tests for state transitions, role/ownership restrictions, invalid input, draft visibility, and history. Their presence is verifiable in Git. This log does not claim that Nam Anh manually reran every test or reviewed every line of the PR; that evidence is unavailable. The merge confirms acceptance into `main`, not independent proof of every behavior.
- **Commit / PR:** `7568f62`, merge `9de3d84` (PR #24).

## 3. Corrections and Rejected Suggestions

No specific rejected AI suggestion by Nam Anh for issues #1 or #3 is documented in the retained conversation or commits. The SDK mismatch and placeholder-password login were verification findings, not evidence that AI proposed an incorrect design. They must not be counted as the assignment's three corrected/rejected AI suggestions. See `../03-ai-corrections.md` for team cases with identifiable evidence.

## 4. Timeline and Contribution

| Date | Work | AI Assistance | Human Evidence |
| --- | --- | --- | --- |
| 08–09/12 | Issue #1 authentication and contract | Code, documentation, explanations, test instructions | HTTP responses supplied by Nam Anh; PR #22 merged |
| 11–12/12 | Issue #3 request/approval flow | Analysis, plan, code, tests, documentation | Git commit and PR #24 merged; no separate manual test log retained |

Nam Anh selected and authorized the issues, requested a separate branch for #1, ran local HTTP checks, and decided to merge #1. AI assisted with implementation and documentation. For #3, the available record establishes Nam Anh's request to analyze, plan, and implement, and the merged code. Any additional manual review should be added by Nam Anh only if performed.

## 5. Reflection

AI accelerated the API scaffold and request-flow implementation. The useful control points were the actual HTTP responses for issue #1 and the automated tests and reviewable commits for issue #3. The record is incomplete: the original issue wording, full AI responses, and a separate human test transcript for #3 are not preserved here. Future work should log prompts, output assessments, manual checks, and any rejected suggestions at the time they occur.

### N-04 — 12/12/2026 — Issue #4: Supplier and Quotation APIs

- **Prompt (translated from Vietnamese):** "Okay, agreed — now please implement issue #4 according to the plan you analyzed."
- **Follow-up decision from Nam Anh:** Return the request when budget is insufficient or the limit is exceeded; when totals tie, prefer shorter delivery time.
- **AI-assisted output:** Supplier and quotation models, JSON APIs, comparison calculation, configurable budget/limit gate, migration, tests, and API documentation on branch `feat/issue-4-suppliers-quotations`.
- **Evaluation and verification:** Built with .NET 10 (zero errors/warnings). The test suite passed 20/20 after the first quotation API test was added. Final verification and peer review should be recorded after the branch is ready. Budget integration with Kiên remains an explicit dependency.
- **Correction status:** The earlier one-quotation exception discussed in planning was a *hypothetical exercise*, not an actual AI suggestion in this implementation. Do not count it as C3. No verified third correction case is claimed here.

### N-05 — 13/12/2026 — Issue #5: Diagram-Aligned Order and Receiving Flow

- **Prompt (translated from Vietnamese):** "Okay, go ahead and implement it."
- **Follow-up decision:** Nam Anh selected "Finance handles all post-order steps" for receipt recording, handover signing, document transfer, and workflow closure.
- **AI-assisted output:** Added a separate `QuotationReturned` path for quotation revisions, explicit quotation rejection, a single PO snapshot from the selected quotation, batch receipts, handover, document transfer, closure, migration, API contract, and an end-to-end integration test.
- **Output evaluation and verification:** The first new integration test failed because the generated order response serialized `status` as a numeric enum, while the API contract and UI expect a string. The response was corrected to `status = request.Status.ToString()`; the full .NET 10 test suite then passed 21/21. The test also exercises wrong/excess goods, partial receipt, full receipt, signature, transfer, and closure.
- **Human verification:** Nam Anh specified the Finance role assignment. Separate human review of the final code and API behavior has not yet been recorded.
- **Correction evidence:** This is a documented AI-generated defect and test-driven correction, but it is not yet entered as the team's C3 case because Nam Anh has not independently reviewed and confirmed it. Do not present the hypothetical one-quotation example as real.

### N-06 — 13/12/2026 — Issue #6: API Documentation and List Queries

- **Prompt (translated from Vietnamese):** "Implement the **API and documentation** task."
- **Context:** Issue #6's 17/12 API/docs milestone, current backend code, API contract, and existing tests.
- **AI-assisted output:** Development Swagger UI backed by the generated OpenAPI document, JWT Bearer scheme and protected-operation requirements, an explicit demo-enablement flag, request search/status filter/sort/pagination, supplier search, English API error titles, and updated backend/API documentation.
- **Output evaluation:** Retained the existing supplier-list array shape and request-list paging shape to avoid breaking frontend callers. Request visibility is applied before searching/counting. Documentation is opt-in outside Development.
- **Verification:** .NET 10 test suite passed 24/24, including a new Swagger/OpenAPI security test and a request search/sort/page visibility test. A deployed frontend-to-API test is a separate 18–20/12 integration milestone and is not claimed here.
- **Correction status:** No fabricated AI correction is claimed. Record a real team-reviewed correction in the group C3 table only when the suggestion, correction, and evidence are available.

### N-07 — 13/12/2026 — Issue #6: Integration Contract Review and API/Swagger Correction

- **Prompts (translated from Vietnamese):** "Okay, perform **Finalize Integration Contract** first"; "Okay, perform **Complete API and Swagger**"; "Okay, perform **Update Documentation**".
- **Context:** The checkout still had placeholder business screens and no DB-02 implementation from Kiên at that point. The earlier N-06 work made Swagger available, but the generated OpenAPI response table reported `200` for operations that actually returned `201` or `204`.
- **AI-assisted output:** Wrote `docs/be05-integration-contract-review.md` with screen-to-endpoint and schema questions explicitly awaiting Trang/Kiên. Added OpenAPI success/error descriptions and media types, query-parameter descriptions, and consistent Problem Details for missing resources. Updated backend and API documentation to match the current code.
- **Observed defect and correction:** A new test for `GET /api/requests?page=abc` initially failed: the API returned `500` instead of the expected `400`. The exception handler was changed to preserve `BadHttpRequestException.StatusCode`; the same test then passed with `application/problem+json`. A malformed-JSON login test also passed with `400`. This records a real test-driven correction of AI-assisted code, but it has **not** been added to the team's C3 table without Nam Anh's independent review and confirmation.
- **Verification:** .NET 10 Release build completed with 0 warnings and 0 errors; 25/25 tests passed after the API changes. The integration contract is still a review draft, and no deployed frontend -> API -> PostgreSQL result is claimed.

### N-08 — 13/12/2026 — Issue #6: Integration Tests and Quotation Read Access

- **Prompt (translated from Vietnamese):** "Perform the Integration Testing and Bug Fixing task."
- **AI-assisted work:** Reviewed the existing role/state/quantity tests; added checks for quotation visibility before need approval, cumulative receipt quantity, stale versions, Finance-only receipt recording, early handover, and insufficient budget or approval limit. Updated `tests/bug-log.md` and `tests/test-plan.md` with observed coverage.
- **Observed defect and correction:** Before the code change, a new test showed that Approver could call quotation comparison for a `Draft` request and receive HTTP 200 with its status/version, while request detail returned 404. Quotation list and comparison now use the same `RequestEndpoints.CanView` rule as request detail. The targeted test failed before the fix and passed afterward.
- **Verification and limit:** 26/26 .NET 10 tests passed and Release build reported 0 warnings/errors. These tests use local SQLite through `RequestApiFactory`; this is not evidence of deployed frontend -> API -> PostgreSQL integration. Nam Anh has not independently confirmed a third group AI-correction case, so `AI-Usage/03-ai-corrections.md` remains at two confirmed cases from this log's perspective.

### N-09 — 13/12/2026 — Issue #6: Backend Report and Defense Draft

- **Prompt (translated from Vietnamese):** "Perform the **Prepare Handoff Materials for Mạnh** task."
- **AI-assisted output:** Prepared `docs/backend-report-draft.md` with the current 11-state diagram, role matrix, API groups, JWT/PBKDF2 explanation, audit/history and PO/receipt rules, demo talking points, and likely defense questions. Corrected `docs/report-outline.md` from 12 to 11 implemented states.
- **Review boundary:** The draft cites local code and test evidence only. Railway dashboard access was supplied, but no public API URL was available at the time, so deployed Swagger, PostgreSQL migration, and frontend-to-API evidence were still marked pending in `tests/deployment-verification.md`. Mạnh had not yet reviewed or received the draft directly through a messaging tool.
