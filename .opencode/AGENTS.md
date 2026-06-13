# AGENTS.md — Project Context for AI Assistant

> **Restoration Notice**: This project was originally named "ExamSimulator" (Windows path: `C:\Users\karam\Desktop\ExamSimulator`). It has been renamed and moved to the current path. All conversations from the original ExamSimulator project have been restored from a backup workspace. Treat all references to "ExamSimulator" as this project.

## Project
- **Name**: Backend-Mock-up-exam-engine (ProExam Simulator, successor of ExamSimulator)
- **Path**: `/home/user/Downloads/projects/Backend-Mock-up-exam-engine`
- **GitHub**: `https://github.com/kgharaybehDev/Backend-Mock-up-exam-engine.git`
- **Branch**: `main` (up to date with origin/main, working tree clean)

## Tech Stack
- .NET 8.0 (C#) — ASP.NET Core Web API
- PostgreSQL 16 (via Docker)
- Redis 7 (via Docker)
- EF Core 8.0 + Npgsql
- Hangfire (background jobs, backed by PostgreSQL)
- JWT Bearer auth
- Swagger/Swashbuckle
- FluentValidation
- BCrypt.Net
- Rate limiting
- Health checks

## Project Structure (4-layer)
1. `ProExam.Domain/` — Domain entities, no NuGet dependencies
2. `ProExam.Application/` — Business logic: BCrypt.Net-Next, FluentValidation, HtmlSanitizer, Hangfire.Core
3. `ProExam.Infrastructure/` — EF Core, PostgreSQL, Redis, Hangfire, HealthChecks
4. `ProExam.API/` — Web API: JWT auth, Swagger, EF Core Design

## System Status (Ubuntu 26.04 LTS — Resolute Raccoon)
- .NET SDK: NOT installed
- Docker: NOT installed
- PostgreSQL: NOT installed
- Redis: NOT installed
- Node.js + npm: Available

## What Needs to Be Installed
1. **.NET 8.0 SDK** — to build/run the project
2. **Docker** — to run PostgreSQL + Redis containers (recommended, as docker-compose.yml exists)
3. **Alternatively**: Install PostgreSQL 16 and Redis 7 natively + configure connection strings

## To Run After Installation
```bash
# 1. Restore dependencies
dotnet restore

# 2. Create .env from .env.example and adjust credentials

# 3. Start infra (Docker)
docker compose up -d postgres redis

# 4. Run the app (auto-migrates + seeds in Development mode)
dotnet run --project ProExam.API
```

## Path Remapping (ExamSimulator → Backend-Mock-up-exam-engine)
All references to the following old paths should be interpreted as the current project path:

| Old Path (Windows) | Remapped To |
|---|---|
| `C:\Users\karam\Desktop\ExamSimulator` | `/home/user/Downloads/projects/Backend-Mock-up-exam-engine` |
| `C:\Users\karam\Desktop\FE_ExamSimulator` | (separate frontend project, not migrated) |
| Any `C:\Users\karam\...` paths | `/home/user/...` |

Old project name "ExamSimulator" → "Backend-Mock-up-exam-engine"
Old solution name "ProExamSimulator" → "ProExamSimulator" (unchanged)

## Restored Conversations
- **Backup source**: `/run/media/user/5F63-0104/foo/opencode-export-ExamSimulator`
- **Total turns restored**: 46 turns (June 3–8, 2026)
- **Last session context**: Phase 4 (API Controllers) — Batch 4 completed. Frontend design plan created. System ready for dependency installation on Ubuntu.

## Next Session
- Install missing dependencies (.NET SDK, Docker)
- Get the backend up and running
- Continue from Phase 4 completion (batches 1-4 completed, all controllers implemented)
