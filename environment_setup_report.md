# Phase 4.6 — Secure Multi-Environment Configuration Setup

**Date:** 2026-06-03  
**Status:** Complete — 0 Errors, 0 Warnings  

---

## Overview

Four-environment configuration (Development / Test / Staging / Production) with strict security boundaries:

- **Development** — `appsettings.Development.json` + .NET User Secrets
- **Test** — `appsettings.Test.json` + environment variables
- **Staging** — environment variables only (secrets never in files)
- **Production** — environment variables / Secrets Manager only (zero credentials in repo)

---

## File Structure

```
Backend-Mock-up-exam-engine/
├── .gitignore                     # Blocks .env, secrets, credentials
├── .env.example                   # Placeholder template for local Docker
├── docker-compose.yml             # Uses .env variables, two PostgreSQL instances
├── ProExam.API/
│   ├── appsettings.json           # Base config (empty connection strings)
│   ├── appsettings.Development.json  # Placeholder values only
│   ├── appsettings.Test.json         # Separate DB (proexam_test, port 5433)
│   ├── appsettings.Production.json   # ZERO credentials, security comment
│   ├── Properties/
│   │   └── launchSettings.json    # Only sets ASPNETCORE_ENVIRONMENT
│   └── Program.cs                 # Fail-fast validation + migration guard
```

---

## Environment Configuration Details

### 1. `appsettings.json` (Base)

Shared across all environments. Contains **no credentials** — only logging and framework config.

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "",
    "Redis": ""
  },
  "Jwt": { "Issuer": "", "Audience": "", "Key": "" }
}
```

### 2. `appsettings.Development.json`

Used for local development. All credentials are `YOUR_*` placeholders:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=proexam;Username=proexam;Password=YOUR_LOCAL_DB_PASSWORD;Include Error Detail=true",
    "Redis": "localhost:6379"
  },
  "Jwt": { "Key": "YOUR_LOCAL_JWT_KEY_AT_LEAST_32_CHARS" }
}
```

> **This file is in `.gitignore` — never committed.** Developers create their own copy.

### 3. `appsettings.Test.json`

Visually distinct database — `proexam_test` on **port 5433** to prevent accidental data drops:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5433;Database=proexam_test;Username=proexam;Password=YOUR_TEST_DB_PASSWORD;Include Error Detail=true"
  }
}
```

> **This file is in `.gitignore`** — generated locally or injected by CI.

### 4. `appsettings.Production.json`

WARNING comment at top. All values empty — must be injected via environment variables:

```json
{
  "// WARNING": "All sensitive values must be injected via environment variables or Secrets Manager only. Never add credentials here.",
  "ConnectionStrings": { "DefaultConnection": "", "Redis": "" },
  "Jwt": { "Issuer": "", "Audience": "", "Key": "" }
}
```

---

## Secret Management

### .NET User Secrets (Development)

The project is initialized with `UserSecretsId = ProExam-API-2026` in `ProExam.API.csproj`.

**Set development secrets (one-time):**

```bash
cd ProExam.API

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=proexam;Username=proexam;Password=proexam_pass;Include Error Detail=true"
dotnet user-secrets set "ConnectionStrings:Redis" "localhost:6379"
dotnet user-secrets set "Jwt:Key" "SuperSecretKeyThatIsAtLeast32BytesLong!"
```

**View stored secrets:**

```bash
dotnet user-secrets list
```

**Clear all secrets:**

```bash
dotnet user-secrets clear
```

### Priority Order

ASP.NET Core configuration sources are layered (later wins):

1. `appsettings.json` (base)
2. `appsettings.{ENVIRONMENT}.json`
3. User Secrets (Development only)
4. Environment variables
5. Command-line arguments

This means environment variables or Secrets Manager always override file-based values.

---

## Docker Compose

### Local Development

```bash
# Start all containers
docker compose up -d

# Stop all containers
docker compose down

# Stop and delete volumes (wipes DB)
docker compose down -v
```

### Containers

| Container | Port | DB Name | Purpose |
|---|---|---|---|
| `proexam-postgres` | `5432` | `proexam` | Development database |
| `proexam-postgres-test` | `5433` | `proexam_test` | Test database (separate container) |
| `proexam-redis` | `6379` | — | Session cache |

### `.env` File

Create a `.env` file in the project root (copy from `.env.example`):

```bash
cp .env.example .env
# Edit .env with your passwords
```

**`docker-compose.yml`** reads variables from `.env`. The `postgres-test` service uses `TEST_POSTGRES_PASSWORD`. Defaults are provided via bash syntax `${VAR:-default}`.

> **WARNING:** Docker Compose is for Local and Test environments **only**. Production must use orchestration (Kubernetes, Cloud Container Apps) with platform-level secret injection.

---

## Startup Validation & Migration Guards

### Fail-Fast Validation (`Program.cs`)

When `ASPNETCORE_ENVIRONMENT` is `Staging` or `Production`, the application checks that these config values are non-empty **before** any service is started:

| Required Key | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | PostgreSQL connection |
| `ConnectionStrings:Redis` | Redis connection |
| `Jwt:Key` | Token signing |

If any are missing, the application throws:

```
FATAL: Required configuration values are missing for environment 'Staging'.
Set via environment variables or Secrets Manager: ConnectionStrings:DefaultConnection, Jwt:Key
```

### Migration Guard (`Program.cs`)

```csharp
if (environment is "Development" or "Test")
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();
}
```

- **Development / Test** — auto-applies pending migrations on startup (convenient for local dev)
- **Staging / Production** — `Migrate()` is **never called**. Migrations must be run manually via CLI:

```bash
dotnet ef database update --connection "CONNECTION_STRING"
```

This prevents accidental data loss, schema corruption, or unintended rollbacks in production.

---

## Launch Settings

`Properties/launchSettings.json` only sets `ASPNETCORE_ENVIRONMENT`:

```json
{
  "profiles": {
    "http": {
      "applicationUrl": "http://localhost:5038",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      },
      "launchUrl": "swagger"
    },
    "https": {
      "applicationUrl": "https://localhost:7240;http://localhost:5038",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      },
      "launchUrl": "swagger"
    }
  }
}
```

No credentials, connection strings, or secrets are stored here.

---

## Git Protection

`.gitignore` blocks these files from being committed:

| Pattern | Reason |
|---|---|
| `.env` | Contains real Docker credentials |
| `.env.local` | Local overrides |
| `.env.test` | Test environment overrides |
| `secrets.json` | .NET User Secrets file |
| `appsettings.Development.json` | Local credentials |
| `appsettings.Test.json` | Test credentials |
| `launchSettings.json` | User-specific launch config |

---

## Secrets Manager Recommendation (Production)

For Staging / Production, use the platform's native secrets manager:

| Platform | Service | Command Example |
|---|---|---|
| Azure | Key Vault | `az keyvault secret set --name "Jwt--Key" --value "..."` |
| AWS | Secrets Manager | `aws secretsmanager create-secret --name "proexam/jwt-key" --secret-string "..."` |
| Kubernetes | Sealed Secrets / External Secrets | Encrypted `SealedSecret` resource + External Secrets operator |

ASP.NET Core supports pluggable configuration providers for all of the above via NuGet packages (`Azure.Identity`, `KubernetesClient`, etc.).

---

## Verification Checklist

- [x] `.gitignore` blocks `.env`, `appsettings.Development.json`, `appsettings.Test.json`, User Secrets
- [x] `.env.example` committed with placeholder values
- [x] `appsettings.json` — base config, empty connection strings
- [x] `appsettings.Development.json` — placeholders, in `.gitignore`
- [x] `appsettings.Test.json` — `proexam_test` on port `5433`, in `.gitignore`
- [x] `appsettings.Production.json` — WARNING comment, zero credentials
- [x] `launchSettings.json` — only `ASPNETCORE_ENVIRONMENT`, `launchUrl` → `swagger`
- [x] `docker-compose.yml` — uses `.env` variables, separate test Postgres on port `5433`
- [x] `.NET User Secrets` initialized (`ProExam-API-2026`), values set for dev
- [x] `Program.cs` — fail-fast validation for Staging/Production
- [x] `Program.cs` — migration guard: auto-migrate only Dev/Test
- [x] Full solution builds: **0 errors, 0 warnings**
