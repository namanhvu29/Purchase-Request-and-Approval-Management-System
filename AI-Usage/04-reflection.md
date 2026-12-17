# Reflection & Lessons Learned on Using AI

## 1. Where AI Accelerated Development
- **Planning and Scaffolding:** Quickly generated the initial requirements traceability matrix, REST API contract drafts, React 19 + TypeScript role-guarded workspaces, EF Core entities/migrations, and the structured `AI-Usage/` logging templates.
- **XML/XSD and Automated Verification:** Accelerated drafting `quotation.xsd` (XSD 1.0), valid/invalid XML sample sets, 48 xUnit integration tests (`WebApplicationFactory<Program>`), and repeatable PowerShell verification scripts (`smoke-test-api.ps1` and `e2e-verify-deployed.ps1`).
- **Deployment Troubleshooting and Documentation:** Helped diagnose cross-platform defects (`BUG-001` SQLite file lock on Windows, PowerShell 5.1 `ContentType` and UTF-8 encoding quirks, Railway CORS/Npgsql setup) and organize the 30-page final report with synchronized diagrams and tables.

## 2. Common AI Risks and Mistakes Observed in This Project
- Tendency to assume undecided rules (`[Undecided]`) as fixed requirements (for example, introducing multi-department workflows, payment or warehouse inventory steps, or coercing unquoted monetary values to `0` instead of `null`).
- Occasionally suggesting specifications incompatible with standard `.NET 10` libraries (such as XSD 1.1 `<xs:assert>`) or overlooking reverse proxy, CORS headers, enum string serialization, or Windows/PowerShell platform quirks.
- Treating technically correct validation output as sufficient UI feedback. In C5, the XML import correctly rejected invalid files, but Nam Anh's review showed that raw XSD and arithmetic errors needed plain-language instructions before Procurement users could act on them.

## 3. Team Quality Control Rules
- Every AI-assisted artifact must pass concrete verification (`dotnet build`, `dotnet test`, `curl`/PowerShell checks, live browser testing, and manual numerical reconciliation against the Finance Dashboard) and peer review through Pull Requests before merging.
