# Local Development Environment — Quick Start

This guide walks through spinning up the ProExam API dependencies (PostgreSQL + Redis) via Docker and applying the EF Core migration.

---

## Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) installed and running
- [.NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) installed
- This repository cloned to your machine

---

## Step 1: Start Docker Containers

From the repository root (where `docker-compose.yml` lives):

```bash
docker compose up -d
```

This starts two containers:

| Container | Image | Port | Purpose |
|---|---|---|---|
| `proexam-postgres` | postgres:16-alpine | `5432` | Primary database |
| `proexam-redis` | redis:7-alpine | `6379` | Exam session / autosave cache |

Verify both are healthy:

```bash
docker compose ps
```

Both should show `Up` and `(healthy)` within a few seconds.

---

## Step 2: Apply EF Core Migration

The database is empty after the first container start. Run the existing migration to create all 22 tables:

```bash
cd ProExam.API
dotnet ef database update --connection "Host=localhost;Port=5432;Database=proexam;Username=proexam;Password=proexam_pass"
```

If you get a "command not found" error, install the EF Core CLI tool first:

```bash
dotnet tool install --global dotnet-ef
```

Then retry the `database update` command above.

---

## Step 3: Start the API

```bash
dotnet run --project ProExam.API
```

The API starts on `http://localhost:5000` and `https://localhost:5001` (Kestrel default ports).

---

## Step 4: Access Swagger UI

Open your browser:

```
http://localhost:5000/swagger
```

You should see the full ProExam API documentation with all 64 endpoints grouped by controller.

### Testing Authenticated Endpoints

1. Hit **POST /api/v1/auth/register** to create a Candidate account (or use any existing credentials).
2. Hit **POST /api/v1/auth/login** with the credentials.
3. Copy the `token` value from the response.
4. In Swagger UI, click the **Authorize** button (top-right) and paste `Bearer <token>`.
5. Now you can call any endpoint the user's role permits.

---

## Quick Commands Reference

```bash
# Start services
docker compose up -d

# Stop services (preserves volumes)
docker compose down

# Stop services and delete volumes (wipes DB + Redis)
docker compose down -v

# View logs
docker compose logs -f

# Apply migration
cd ProExam.API && dotnet ef database update --connection "Host=localhost;Port=5432;Database=proexam;Username=proexam;Password=proexam_pass"

# Run API
dotnet run --project ProExam.API

# Regenerate migration (if entities changed)
dotnet ef migrations add MigrationName --project ProExam.Infrastructure --startup-project ProExam.API
```

---

## Troubleshooting

| Symptom | Likely Fix |
|---|---|
| `docker compose` command not found | Use `docker-compose` (with hyphen) on older Docker versions |
| Port 5432 already in use | Stop your local PostgreSQL service or change the host port in `docker-compose.yml` |
| `dotnet ef` not found | Run `dotnet tool install --global dotnet-ef` |
| Migration fails: "role proexam does not exist" | The container may still be initializing; wait 5s and retry |
| API won't start: "Connection refused" | Docker containers are not running; run `docker compose up -d` |
