# AI Tools and Project Timeline

## 1. AI tools used by the team

| Team member | AI tool | Main use | Data handling |
| --- | --- | --- | --- |
| Nam Anh | ChatGPT / Codex (API workspace; earlier model unverified) | Analyze, plan, and implement issues #1 and #3, draft the API contract, and develop tests | Keep passwords, tokens, and keys out of the log. See [Nam Anh's log](logs/namanh.md). |
| Trang | Claude Code (Claude Opus 5.5), Codex (model unrecorded) | Build and refine the React and TypeScript frontend, connect APIs, review code, run checks, and verify the deployed app | Keep credentials and private configuration out of the log. See [Trang's log](logs/trang.md). |
| Kiên | Unrecorded | ERD, PostgreSQL migrations, and reporting queries | Keep live connection strings out of the log. |
| Mạnh | Antigravity (Gemini) | Review the repository, prepare the checklist and XSD 1.0, integrate XML validation, write xUnit tests, and draft the report and demo script | Use fabricated sample data. |

## 2. Timeline (8–20 December 2026)

| Date | Work | AI-assisted activity | Verification |
| --- | --- | --- | --- |
| 8 Dec | Project setup and BE-01 | Set up the repository, scaffold JWT authentication, and draft the API contract. | Run `dotnet build` and check HTTP behavior for five roles. |
| 9 Dec | BE-01 review | Review PR #22 and identify decisions still pending. | PR #22 merged. |
| 10 Dec | QA-01 | Draft the requirements checklist, report outline, AI evidence package, quotation XSD, three sample XML files, and initial xUnit tests. | Run `dotnet test` for XSD validation and API authentication. |
| 11–12 Dec | BE-02 / issue #3 | Analyze and implement request and approval endpoints, tests, and API documentation. | Commit `7568f62`. PR #24 merged as `9de3d84`. See Nam Anh's log for available evidence. |
| 13 Dec | QA-03 and BE-03–04 | Integrate XML quotation import and export with XSD validation. Add round-trip and rollback tests. | All seven XML/XSD tests passed. PR #30 merged as `0516b90`. |
| 14 Dec | BE-05, FE-02–03, and QA-04/05 preparation | Update Swagger and API queries. Build the request, quotation, and purchase order UI. Draft the report and demo script. | Frontend build ran. The `main` backend test run had 21 passes and 5 failures linked to BUG-001 at that point. |
| 15 Dec | Trang · FE-04 and Admin | Build receiving, handover, the Finance Dashboard, Cloudflare Pages configuration, user accounts, and monthly budget. | Trang checked delivery history, reloaded after handover, and changed the Dashboard date range. The Network screenshot shows Pages calling Railway and receiving `200 OK`. PRs #39 and #44. |
| 19–20 Dec | QA-05 and submission | Assemble the report, AI evidence, slides, and video, and perform final checks. | Planned cross-check by all four team members. |
