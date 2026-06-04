# Docker Compose Setup Report

**Date:** 2026-06-03  
**Status:** Ready  

---

## Containers

| Container Name | Image | Port (Host:Container) | Purpose |
|---|---|---|---|
| `proexam-postgres` | postgres:16-alpine | `5432:5432` | Primary relational database (22 tables) |
| `proexam-redis` | redis:7-alpine | `6379:6379` | Exam session cache / autosave storage |

Both containers have health checks configured and use `restart: unless-stopped`. PostgreSQL data is persisted via a named Docker volume (`postgres_data`).

---

## Connection Strings

### PostgreSQL (`ConnectionStrings:DefaultConnection`)

```
Host=localhost;Port=5432;Database=proexam;Username=proexam;Password=proexam_pass;Include Error Detail=true
```

| Property | Value |
|---|---|
| Host | localhost |
| Port | 5432 |
| Database | proexam |
| Username | proexam |
| Password | proexam_pass |
| Include Error Detail | true (enables detailed EF Core errors in development) |

### Redis (`ConnectionStrings:Redis`)

```
localhost:6379
```

Simple host:port format, no authentication (local development only).

---

## Configuration Updated

**File:** `ProExam.API/appsettings.Development.json`

Added the following sections:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=proexam;Username=proexam;Password=proexam_pass;Include Error Detail=true",
    "Redis": "localhost:6379"
  },
  "Jwt": {
    "Issuer": "ProExam",
    "Audience": "ProExam",
    "Key": "SuperSecretKeyThatIsAtLeast32BytesLong!"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Hangfire": "Warning"
    }
  }
}
```

**What each section wires to:**

| Config Key | Consumed By | Purpose |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `ApplicationDbContext` (EF Core Npgsql), Hangfire (PostgreSQL storage), HealthChecks (database) | All relational data + background job storage |
| `ConnectionStrings:Redis` | `ConnectionMultiplexer` singleton, HealthChecks (Redis) | Exam session state, autosave, flagging |
| `Jwt:Issuer` | JWT Bearer token validation | Validates the `iss` claim |
| `Jwt:Audience` | JWT Bearer token validation | Validates the `aud` claim |
| `Jwt:Key` | JWT signing key (symmetric HMAC-SHA256) | Signs and validates tokens |

---

## Migration Status

The EF Core migration `20260603035701_InitialCreate` already exists in `ProExam.Infrastructure/Persistence/Migrations/`. It creates all 22 tables with FKs, CHECK constraints, indexes, and snake_case naming.

Apply it against the Docker database:

```bash
cd ProExam.API
dotnet ef database update --connection "Host=localhost;Port=5432;Database=proexam;Username=proexam;Password=proexam_pass"
```

---

## Verification Checklist

- [x] `docker-compose.yml` created at repository root
- [x] PostgreSQL 16 (Alpine) container configured
- [x] Redis 7 (Alpine) container configured
- [x] Health checks defined for both containers
- [x] Named volume `postgres_data` for data persistence
- [x] `appsettings.Development.json` updated with correct connection strings
- [x] JWT development key provided (32-byte placeholder)
- [x] Hangfire logging suppressed to `Warning` level in development
- [x] `LOCAL_READY.md` quick-start guide created
- [x] EF Core migration command documented
- [x] Swagger URL documented
