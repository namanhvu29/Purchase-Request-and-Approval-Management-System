# AI Usage Evidence (`AI-Usage`)

This directory stores the complete AI usage disclosure package for Project SSI-03 (worth **1.0 / 10 points** according to the course rubric).

## Structure of the 7 Required Components
1. [01-tools-and-timeline.md](01-tools-and-timeline.md) — List of AI tools used & project progress timeline.
2. `logs/<member>.md` — Full prompt logs, AI output evaluations, and human verification records:
   - [logs/namanh.md](logs/namanh.md)
   - [trang.md](trang.md) (and [logs/trang.md](logs/trang.md))
   - [logs/kien.md](logs/kien.md)
   - [logs/manh.md](logs/manh.md)
3. [02-contribution-map.md](02-contribution-map.md) — Member contribution map & team sign-off.
4. [03-ai-corrections.md](03-ai-corrections.md) — Summary of **at least 3 cases** where the team modified or rejected AI suggestions.
5. [04-reflection.md](04-reflection.md) — Team reflection, lessons learned, and limitations of using AI.

## Daily Logging Conventions
- Each member updates their own file under `logs/` (or their personal log file) after each working day to avoid Git conflicts and prevent last-minute rush on 19/12.
- **STRICTLY PROHIBITED:** Never paste passwords, JWT Signing Keys, PostgreSQL connection strings, live tokens, or personal data into prompts or log files.
- Every AI-assisted code artifact or document must explicitly record **how it was verified by a human** (`dotnet build`, `dotnet test`, `curl`, browser testing, manual calculation reconciliation, etc.) together with the related **commit hash**.
