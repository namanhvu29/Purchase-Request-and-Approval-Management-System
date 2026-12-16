# Reflection & Lessons Learned on Using AI

*(To be expanded with final summary notes on 19/12/2026 after all end-to-end verification and defense preparation conclude.)*

## 1. Where AI Accelerated Development
- *(Documented per phase: scaffolding project checklists, API contracts, React/TypeScript screens, XSD 1.0 schema and xUnit test templates, deployment checklists, and spotting potential security defects early.)*

## 2. Common AI Risks and Mistakes Observed in This Project
- Tendency to assume undecided rules (`[Undecided]`) as fixed requirements (for example, introducing multi-department workflows, payment or warehouse inventory steps, or coercing unquoted monetary values to `0` instead of `null`).
- Occasionally suggesting specifications incompatible with standard `.NET 10` libraries (such as XSD 1.1 `<xs:assert>`) or overlooking reverse proxy, CORS headers, enum string serialization, or Windows/PowerShell platform quirks.
- Treating technically correct validation output as sufficient UI feedback. In C5, the XML import correctly rejected invalid files, but Nam Anh's review showed that raw XSD and arithmetic errors needed plain-language instructions before Procurement users could act on them.

## 3. Team Quality Control Rules
- Every AI-assisted artifact must pass concrete verification (`dotnet build`, `dotnet test`, `curl`/PowerShell checks, live browser testing, and manual numerical reconciliation against the Finance Dashboard) and peer review through Pull Requests before merging.
