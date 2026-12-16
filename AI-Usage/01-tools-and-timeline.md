# AI Tools Register & Usage Timeline

## 1. AI Tools Used by the Team
*(Record the full tool name, version/model, and primary purpose for each team member.)*

| Member | AI Tool | Primary Purpose | Security Note |
| --- | --- | --- | --- |
| Nam Anh | ChatGPT / Codex (API workspace; earlier model not independently verifiable) | Analyze, plan, and implement backend issues #1 and #3 (and subsequent backend tasks); draft API contract and tests | Do not record passwords, tokens, or keys; see `logs/namanh.md` |
| Trang | Claude Code (Claude Opus 5.5) | Build React 19 + TypeScript frontend (`FE-01..04`), refine UI/UX, and integrate APIs (`trang.md`) | Never paste real tokens |
| Kiên | *(To be filled)* | Reference ERD design, PostgreSQL migrations, and dashboard aggregation queries | Never paste real connection strings |
| Mạnh | Antigravity (Gemini) | Repository analysis, checklist & XSD 1.0 schema design, XML/XSD API integration, xUnit tests, live verification scripts, demo scripts, and report drafting | Use synthetic sample data only |

---

## 2. AI Usage Progress Timeline (08–20/12/2026)

| Date | Phase | AI-Assisted Activities | Team Verification |
| --- | --- | --- | --- |
| 08/12 | Setup & `BE-01` | Set up repository structure, JWT auth scaffold, and draft `api-contract.md` | `dotnet build`, 5-role HTTP endpoint checks |
| 09/12 | `BE-01` merge & prep | Review PR #22 and audit undecided design points | PR #22 successfully merged |
| 10/12 | `QA-01` | Build requirements checklist, report outline, `AI-Usage` framework, `quotation.xsd` + 3 XML samples + xUnit test suite | Ran `dotnet test` verifying XSD & Auth API tests |
| 11–12/12 | `BE-02` / issue #3 | AI-assisted analysis, plan, request/approval endpoints, tests, and API documentation | Commit `7568f62`; PR #24 merged as `9de3d84`. Separate manual test transcript not retained; see `logs/namanh.md` |
| 13/12 | `QA-03`, `BE-03..04` | Integrated XML quotation import/export + `quotation.xsd` validation (`QuotationXml.cs`) and round-trip/rollback integration tests | Ran `dotnet test` (7/7 XML/XSD tests passed); PR #30 merged (`0516b90`) |
| 14/12 | `BE-05`, `FE-02..03`, `QA-04/05` prep | Nam Anh completed Swagger/list queries (`BE-05`); Trang completed request/quotation/PO screens (`FE-02..03`); Mạnh drafted report, 7–10 min demo script, and consolidated `AI-Usage` | `dotnet test` on `main` (`21 passed`, 5 failed due to `BUG-001` pending `QA-02` merge); `npm run build` |
| 15–18/12 | `QA-02`, `QA-04`, `DB-01..05`, `FE-04` | *(To be updated after finalizing DB, Dashboard, and Railway + Cloudflare Pages deployment)* | |
| 15/12 | Finance monthly budget correction | Nam Anh identified that AI-assisted quotation approval checked the budget without deducting it; the fix added an atomic deduction and replaced the Finance screen's sample balance (C6). | Integration test covers one deduction, insufficient funds on a later approval, and rollback after a write failure; `e9e869d`, PR #41 merged as `c400d97`. |
| 16/12 | Procurement XML import feedback | Nam Anh rejected raw XSD/arithmetic error text as user-facing feedback and directed AI to show clear corrective guidance for invalid quotation XML (C5). | Four actual API error responses supplied by Nam Anh; frontend build and PR #55 checks passed; `626d5d0` merged as `eb0a084`. No post-merge browser retest is recorded. |
| 19–20/12 | `QA-05` & Final Submission | Finalize report, `AI-Usage`, slides, demo video, and final verification | Cross-check by all 4 team members |
