# Batch 1 Report — AuthController & CandidateController

> **Phase:** 4 — API Controllers (Batch 1 of N)  
> **Target Solution Build:** 0 errors, 0 warnings  
> **Date:** 2026-06-03

---

## 1. Endpoints Created

### AuthController — `api/v1/auth`

| # | Method | Route | Auth | Rate Limit | Success | Errors |
|---|--------|-------|------|------------|---------|--------|
| 1 | `POST` | `/api/v1/auth/register` | Public | 5/min/IP | `201` ApiResponse\<RegisterResponseDto\> | `409` Conflict (duplicate email), `422` Validation |
| 2 | `POST` | `/api/v1/auth/login` | Public | 5/min/IP | `200` ApiResponse\<LoginResponseDto\> | `401` Invalid credentials, `403` Disabled/Suspended |
| 3 | `POST` | `/api/v1/auth/refresh` | Public | — | `200` ApiResponse\<RefreshTokenResponseDto\> | `401` Invalid/expired token |
| 4 | `POST` | `/api/v1/auth/logout` | Authenticated | — | `204` No Content | `401` Missing/invalid token |
| 5 | `POST` | `/api/v1/auth/register-expert` | Admin | — | `201` ApiResponse\<RegisterExpertResponseDto\> | `401`, `403`, `409` Duplicate email |

**File:** `ProExam.API/Controllers/AuthController.cs`

### CandidateController — `api/v1/candidates`

| # | Method | Route | Auth | Rate Limit | Success | Errors |
|---|--------|-------|------|------------|---------|--------|
| 6 | `GET` | `/api/v1/candidates/me` | Candidate | 100/min/user | `200` ApiResponse\<CandidateDto\> | `401`, `403`, `404` Profile not found |
| 7 | `PUT` | `/api/v1/candidates/me` | Candidate | 100/min/user | `200` ApiResponse\<CandidateDto\> | `401`, `403`, `422` Validation |
| 8 | `GET` | `/api/v1/candidates/me/attempts` | Candidate | 100/min/user | `200` ApiResponse\<PagedResult\<CandidateAttemptDto\>\> | `401`, `403` |

**File:** `ProExam.API/Controllers/CandidateController.cs`

---

## 2. Rate Limiting Rules

Configured in `Program.cs` using ASP.NET Core's built-in `AddRateLimiter()` with `System.Threading.RateLimiting`:

| Policy Name | Permit Limit | Window | Queue | Applied To |
|-------------|-------------|--------|-------|------------|
| `Auth` | **5** requests | **1 minute** per IP | 0 (drop) | `POST /api/v1/auth/register`, `POST /api/v1/auth/login` |
| `Default` | **100** requests | **1 minute** per user | 0 (drop) | All other authenticated endpoints |

**Rejection response:** `429 Too Many Requests` (set via `options.RejectionStatusCode = 429`).

**Usage:** Auth endpoints are decorated with `[EnableRateLimiting("Auth")]`. Default rate limit applies globally; no explicit attribute needed for non-auth endpoints.

---

## 3. Authorization Roles

Enforced via `[Authorize]` and `[Authorize(Roles = "...")]` attributes:

| Endpoint | Attribute | Role Check |
|----------|-----------|------------|
| `POST /api/v1/auth/register` | `[AllowAnonymous]` | None |
| `POST /api/v1/auth/login` | `[AllowAnonymous]` | None |
| `POST /api/v1/auth/refresh` | `[AllowAnonymous]` | None |
| `POST /api/v1/auth/logout` | `[Authorize]` | Any valid JWT token |
| `POST /api/v1/auth/register-expert` | `[Authorize(Roles = "Admin")]` | `Role` claim must be `"Admin"` |
| `GET /api/v1/candidates/me` | `[Authorize(Roles = "Candidate")]` | `Role` claim must be `"Candidate"` |
| `PUT /api/v1/candidates/me` | `[Authorize(Roles = "Candidate")]` | `Role` claim must be `"Candidate"` |
| `GET /api/v1/candidates/me/attempts` | `[Authorize(Roles = "Candidate")]` | `Role` claim must be `"Candidate"` |

**Implementation:** JWT Bearer authentication configured in `Program.cs` with `AddJwtBearer()`. The `CurrentUserService` (`ProExam.API/Services/CurrentUserService.cs`) implements `ICurrentUserService` and extracts `UserId`, `Email`, `RoleId` from `ClaimsPrincipal`.

---

## 4. ApiResponse\<T\> Envelope Usage

All **2xx success** responses are wrapped in the `ApiResponse<T>` envelope:

```json
{
  "success": true,
  "data": { ... },
  "correlationId": "uuid-from-middleware"
}
```

**File:** `ProExam.API/Models/ApiResponse.cs`

**Conventions by status code:**

| Status Code | Response Shape | Controller Method |
|-------------|----------------|-------------------|
| `200 OK` | `Ok(ApiResponse<T>.Ok(data, correlationId))` | `Ok()` |
| `201 Created` | `Created(string.Empty, ApiResponse<T>.Ok(data, correlationId))` | `Created()` |
| `204 No Content` | `NoContent()` — **no envelope** | `NoContent()` |

The `correlationId` is injected by `CorrelationIdMiddleware` (reads `X-Correlation-ID` header or generates a UUID, stores in `HttpContext.Items["CorrelationId"]`).

---

## 5. Exception & Error Handling via GlobalExceptionHandler

### Architecture

All errors follow **RFC 7807 ProblemDetails** (`application/problem+json`). Errors are **never** wrapped in `ApiResponse<T>`.

```
                    ┌─────────────────────────────┐
 Request ─────────▶ │   CorrelationIdMiddleware    │
                    └─────────────┬───────────────┘
                                  │
                    ┌─────────────▼───────────────┐
                    │   GlobalExceptionHandler     │
                    │  ┌───────────────────────┐  │
                    │  │  try { await _next }  │  │
                    │  └──────┬────────────┬───┘  │
                    │         │            │      │
                    │   ApiException    Exception  │
                    │         │            │      │
                    │   ProblemDetails   500 + log │
                    └─────────────────────────────┘
```

### Flow

1. **Controller** calls service → receives `Result<T>` or `Result`
2. If `result.IsSuccess == false` → controller throws `ApiException(statusCode, result.Error)`
3. `GlobalExceptionHandler` catches `ApiException` → writes ProblemDetails JSON with the matching status code
4. Any **unhandled Exception** → logs with `TraceId`, returns `500 Internal Server Error` ProblemDetails

### ApiException Constructor Mapping

| Service `Result.Error` Contains | HTTP Status | ProblemDetails Title |
|--------------------------------|-------------|---------------------|
| *Any business error on create/update* | **409 Conflict** | `"Conflict"` |
| *"Invalid email or password"* | **401 Unauthorized** | `"Unauthorized"` |
| *"disabled" or "suspended" in message* | **403 Forbidden** | `"Forbidden"` |
| *"not found" in message* | **404 Not Found** | `"Not Found"` |
| *FluentValidation auto-validation failure* | **422 Unprocessable Entity** (auto, not via ApiException) | `"Unprocessable Entity"` |
| *Rate limit exceeded* | **429 Too Many Requests** (auto, not via ApiException) | — |

### Example ProblemDetails Response

```json
{
  "type": "https://proexam.io/errors/409",
  "title": "Conflict",
  "status": 409,
  "detail": "An account with this email address already exists.",
  "instance": "/api/v1/auth/register"
}
```

### Files

| File | Purpose |
|------|---------|
| `ProExam.API/Exceptions/ApiException.cs` | Custom exception carrying `StatusCode` and message |
| `ProExam.API/Middleware/GlobalExceptionHandler.cs` | Middleware that catches `ApiException` and `Exception`, writes ProblemDetails |
| `ProExam.Program.cs` | Registers middleware in pipeline: `CorrelationId → GlobalExceptionHandler → RateLimiter → Auth → Controllers` |
| `ProExam.API/Controllers/AuthController.cs` | Throws `ApiException` for business rule violations |
| `ProExam.API/Controllers/CandidateController.cs` | Throws `ApiException` for missing profiles |

---

## Summary of Files Created or Modified

| Layer | File | Action |
|-------|------|--------|
| **API** | `Controllers/AuthController.cs` | **Created** — 5 auth endpoints |
| **API** | `Controllers/CandidateController.cs` | **Created** — 3 candidate endpoints |
| **API** | `Exceptions/ApiException.cs` | **Created** — custom exception with status code |
| **API** | `Extensions/ClaimsPrincipalExtensions.cs` | **Created** — `GetUserId()` helper |
| **API** | `Middleware/GlobalExceptionHandler.cs` | **Modified** — added `ApiException` handling |
| **API** | `Models/ApiResponse.cs` | **Created** — success envelope |
| **API** | `Program.cs` | **Modified** — JWT auth, rate limiting, middleware |
| **API** | `Services/CurrentUserService.cs` | **Created** — JWT claims reader |
| **API** | `ProExam.API.csproj` | **Modified** — added `JwtBearer` reference |
| **Application** | `Auth/DTOs/LoginResponseDto.cs` | **Modified** — spec-aligned shape with nested `User` |
| **Application** | `Auth/DTOs/RefreshTokenRequestDto.cs` | **Created** |
| **Application** | `Auth/DTOs/LogoutRequestDto.cs` | **Created** |
| **Application** | `Auth/DTOs/RegisterExpertRequestDto.cs` | **Created** |
| **Application** | `Auth/Interfaces/IAuthService.cs` | **Modified** — added 3 new methods |
| **Application** | `Auth/Services/AuthService.cs` | **Modified** — updated RegisterAsync return, added stubs |
| **Application** | `Auth/Validators/RegisterRequestValidator.cs` | **Modified** — stronger password/name rules |
| **Application** | `Candidates/DTOs/CandidateAttemptDto.cs` | **Created** |
| **Application** | `Candidates/DTOs/CandidateDto.cs` | **Modified** — added `CreatedAt` |
| **Application** | `Candidates/Interfaces/ICandidateService.cs` | **Modified** — added `GetAttemptsAsync` |
| **Application** | `Candidates/Services/CandidateService.cs` | **Modified** — added `GetAttemptsAsync` |
| **Application** | `Common/Models/PagedResult.cs` | **Created** |
| **Application** | `DependencyInjection.cs` | **Modified** — registers `IAuthService`, `ICandidateService` |
| **Domain** | `Interfaces/Repositories/IBaseRepository.cs` | **Modified** — added `GetQueryable()` |
| **Infrastructure** | `Persistence/Repositories/BaseRepository.cs` | **Modified** — added `GetQueryable()` |
