# ProExam Simulator — Project Map

> **Stack:** .NET 8 Web API · Angular · PostgreSQL · Redis · Clean Architecture  
> **Target:** Nursing licensing exam prep (Qatar/UAE)  
> **North Star Metric:** Completed simulated exam attempts per month

---

## Project Overview

ProExam Simulator is a web-based SaaS platform for professional licensing exam preparation. Candidates take realistic, timed simulated exams drawn randomly from expert-curated test banks and receive detailed diagnostic reports pinpointing weaknesses.

---

## Architecture

### 4-Layer Clean Architecture (dependencies point inward)

```
ProExam.API           → HTTP entry point (Controllers, Middleware, Config)
    │ depends on
ProExam.Application   → Business logic (Services, DTOs, Validation)
    │ depends on
ProExam.Domain        → Core (Entities, Enums, Interfaces) — Zero dependencies
    ▲ implements
ProExam.Infrastructure → Technical details (EF Core, PostgreSQL, Redis, HyperPay)
```

### Key Design Decisions
- **UUID primary keys** — globally unique, distributed-safe
- **Redis write-through** — fast session cache during active exams; PostgreSQL is always the source of truth
- **Pre-generated reports** — immutable `exam_report` + `report_topic_breakdown` created by background jobs
- **Append-only audit log** — compliance, non-repudiation
- **Soft-delete on questions** — cannot hard-delete if referenced in any attempt

---

## Directory Structure

```
Backend-Mock-up-exam-engine/
├── ProExam.API/              Controllers (15 created — Phase 4 Complete), Middleware, Models, Program.cs
│   ├── Controllers/          Auth, Candidate, TestBank, Topic, Question, Exam, Attempt, Report, Payment, Coupon, Expert, Admin, Notification
│   ├── Middleware/           CorrelationIdMiddleware, GlobalExceptionHandler
│   ├── Models/               ApiResponse&lt;T&gt;
│   └── Program.cs            Minimal host with middleware + DI wire-up + /health
├── ProExam.Application/      Services, DTOs, Interfaces, Validation
│   ├── Common/               ICurrentUserService, IDateTimeService, IRedisSessionService, Result
│   ├── Auth/                 Login/Register DTOs, IAuthService, AuthService
│   ├── Candidates/           Candidate CRUD
│   ├── Exams/                Start, Submit, Composition
│   ├── Questions/            CRUD, Attachments
│   ├── TestBanks/            TestBank, Topic
│   ├── Experts/              Expert management
│   ├── Reports/              ExamReport, TopicBreakdown
│   ├── Payments/             Initiate, Webhook
│   ├── Coupons/              Coupon CRUD
│   ├── Notifications/        Send, Read tracking
│   └── Admin/                UserManagement, AuditLogs
├── ProExam.Domain/           Core layer — no external deps
│   ├── Entities/             22 entities (see below)
│   ├── Enums/                UserRole, AccountStatus, ExamStatus, NavigationType, AttemptStatus, etc.
│   └── Interfaces/           Repository interfaces, Service interfaces (IEmailService, IRedisService)
└── ProExam.Infrastructure/   EF Core, Repositories, Redis, HyperPay, Email, Hangfire
    ├── Persistence/          DbContext, Configurations (21), Repositories (17), Migrations
    ├── Cache/                RedisSessionService (IDatabase via IConnectionMultiplexer)
    ├── ExternalServices/     Email (placeholder)
    └── DependencyInjection.cs  DI + Hangfire + HealthChecks + Redis singleton
```

---

## Key Technologies

| Component          | Technology                          | Purpose                            |
|--------------------|-------------------------------------|------------------------------------|
| Backend API        | .NET 8 Web API                      | REST API, business logic           |
| Frontend           | Angular (latest)                    | SPA portals                        |
| Primary Database   | PostgreSQL 15+                      | Persistent relational storage      |
| Session Cache      | Redis                               | Active exam state, autosave        |
| ORM                | Entity Framework Core               | Database access, migrations        |
| Auth               | JWT Bearer Tokens                   | Stateless authentication           |
| Payment Gateway    | HyperPay                            | Payment processing (Qatar/UAE)     |
| Email              | SMTP / SendGrid                     | Notifications, results             |
| Background Jobs    | Hangfire / BackgroundService         | Report generation, async tasks     |
| Documentation      | Swagger / OpenAPI                    | API documentation                  |

---

## Database Schema — 22 Entities

### Identity & Auth
| Entity            | Key Relationships                     | Purpose                              |
|-------------------|---------------------------------------|--------------------------------------|
| `user_role`       | 1:N → user                            | Seeded: Admin(1), Expert(2), Candidate(3) |
| `user`            | 1:1 → candidate, 1:1 → expert         | Base identity (email, password_hash)  |
| `candidate`       | 1:N → exam_attempt, 1:N → payment     | Exam taker profile                    |
| `expert`          | 1:N → test_bank, 1:N → question       | Content creator                       |

### Content / Test Bank
| Entity                 | Key Relationships                  | Purpose                              |
|------------------------|------------------------------------|--------------------------------------|
| `test_bank`            | 1:N → topic, 1:N → exam           | Pool for country+certification       |
| `topic`                | 1:N → question                    | Subject area within a test bank      |
| `question`             | 1:N → attempt_question            | Reusable question (soft-delete)      |
| `question_answer`      | 1:1 → question                    | Correct answer + explanation         |
| `question_attachment`  | N:1 → question                    | Images, PDFs, videos                 |

### Exam & Attempt
| Entity                 | Key Relationships                  | Purpose                              |
|------------------------|------------------------------------|--------------------------------------|
| `exam`                 | 1:N → exam_composition            | Published exam (Draft/Published/Archived) |
| `exam_composition`     | N:1 → topic                       | How many questions per topic         |
| `exam_attempt`         | 1:N → attempt_question            | One candidate's sitting (InProgress→Completed/Abandoned) |
| `attempt_question`     | 1:1 → candidate_answer            | Immutable after completion           |
| `candidate_answer`     | —                                  | What candidate submitted             |

### Reports (pre-generated, immutable)
| Entity                    | Key Relationships             | Purpose                              |
|---------------------------|-------------------------------|--------------------------------------|
| `exam_report`            | 1:1 → exam_attempt            | Aggregate diagnostic report          |
| `report_topic_breakdown` | N:1 → exam_report, N:1 → topic | Per-topic analytics                 |

### Financial & Support
| Entity                   | Key Relationships               | Purpose                              |
|--------------------------|----------------------------------|--------------------------------------|
| `coupon`                 | 1:N → coupon_applicability      | Admin-managed discount codes         |
| `coupon_applicability`   | —                                | Polymorphic (Exam/TestBank/SiteWide) |
| `payment`               | N:1 → coupon (nullable)          | Immutable once Completed             |
| `notification`          | N:1 → user                       | Result, Reminder, Marketing          |
| `audit_log`             | N:1 → user                       | Append-only compliance               |
| `feedback`              | N:1 → question, N:1 → expert     | Expert quality control on questions  |

---

## API Endpoints

| Controller           | Key Endpoints                                                                     | Access          |
|----------------------|-----------------------------------------------------------------------------------|-----------------|
| AuthController       | POST /auth/login, POST /auth/register, POST /auth/refresh, POST /auth/logout, POST /auth/register-expert | Mixed |
| CandidateController  | GET /candidates/me, PUT /candidates/me, GET /candidates/me/attempts               | Candidate       |
| TestBankController   | GET /test-banks, GET /test-banks/{id}, POST /test-banks, PUT /test-banks/{id}, DELETE /test-banks/{id} | Admin/Expert    |
| TopicController      | GET /test-banks/{id}/topics, POST /test-banks/{id}/topics, PUT /test-banks/{id}/topics/{topicId}, DELETE /test-banks/{id}/topics/{topicId} | Admin/Expert    |
| QuestionController   | GET /topics/{id}/questions, GET /questions/{id}, POST /topics/{id}/questions, PUT /questions/{id}, DELETE /questions/{id}, POST /questions/{id}/attachments, DELETE /questions/{id}/attachments/{attachmentId} | Admin/Expert    |
| ExamController       | GET /exams, GET /exams/{id}, POST /exams, PUT /exams/{id}, PUT /exams/{id}/publish, PUT /exams/{id}/archive, DELETE /exams/{id}, GET /exams/{id}/attempts | Mixed           |
| AttemptController    | POST /exams/{id}/start, GET /attempts/{id}, PUT /attempts/{id}/questions/{aqId}/answer, PUT /attempts/{id}/questions/{aqId}/flag, POST /attempts/{id}/submit, POST /attempts/{id}/abandon | Mixed           |
| ReportController     | GET /reports/{attemptId}                                                          | Candidate/Admin/Expert |
| PaymentController    | POST /payments/initiate, POST /payments/webhook, GET /payments/me, GET /payments/{paymentId} | Mixed           |
| CouponController     | GET /coupons, GET /coupons/{id}, POST /coupons/validate, POST /coupons, PUT /coupons/{id}, DELETE /coupons/{id} | Mixed           |
| ExpertController     | GET /experts, GET /experts/{id}, GET /experts/me, PUT /experts/{id}/verify        | Mixed           |
| AdminController      | GET /admin/users, GET /admin/users/{id}, PUT /admin/users/{id}/status, GET /admin/users/{id}/attempts, GET /admin/payments, GET /admin/audit-logs, GET /admin/audit-logs/{id} | Admin           |
| NotificationController| GET /notifications, PUT /notifications/{id}/read, PUT /notifications/read-all, POST /notifications/send | Mixed          |

---

## Environment Variables

Configuration is managed via ASP.NET Core's multi-environment `appsettings.{ENVIRONMENT}.json` + `.NET User Secrets` (Development) + environment variables (Staging/Production). See `environment_setup_report.md` for full details.

| Env Name | Config Source | Secret Storage |
|---|---|---|
| Development | `appsettings.Development.json` + User Secrets | `dotnet user-secrets` |
| Test | `appsettings.Test.json` + environment variables | Environment variables |
| Staging | Environment variables only | Platform Secrets Manager |
| Production | Environment variables only | Platform Secrets Manager |

---

## Deployment

Docker Compose is used for local development and test environments only. Production deployments target orchestrated platforms (Kubernetes / Cloud Container Apps) with platform-level secret injection.

---

## Development Workflow

### Development Order (API-First)
```
Domain Entity → Repository Interface → DTO → Service Interface →
Service Implementation → Repository Implementation → Controller → Tests
```

### Role Permissions Matrix
| Action                     | Admin | Expert | Candidate |
|----------------------------|-------|--------|-----------|
| Manage users               | ✅    | ❌     | ❌        |
| Create/edit test banks     | ✅    | ✅     | ❌        |
| Create/edit questions      | ✅    | ✅     | ❌        |
| Create/edit exams          | ✅    | ✅     | ❌        |
| Manage coupons             | ✅    | ❌     | ❌        |
| View audit logs            | ✅    | ❌     | ❌        |
| Take exam attempts         | ❌    | ❌     | ✅        |
| View own reports           | ❌    | ❌     | ✅        |
| View all reports           | ✅    | ✅     | ❌        |
| Make payments              | ❌    | ❌     | ✅        |

---

## Application Layer Summary

### Modules (12 modules, +80 source files)

| Module       | DTOs | Service Interface | Service Implementation | Validators         |
|--------------|------|-------------------|------------------------|--------------------|
| Common       | —    | ICurrentUserService, IDateTimeService, IRedisSessionService | — | — |
| Auth         | LoginRequestDto, LoginResponseDto, RegisterRequestDto | IAuthService | AuthService | LoginRequestValidator, RegisterRequestValidator |
| Candidates   | CandidateDto, UpdateCandidateDto, CandidateAttemptDto | ICandidateService | CandidateService | UpdateCandidateValidator |
| Exams        | ExamDto, ExamCompositionDto, CreateExamDto, ExamListItemDto, ExamDetailDto, AttemptStartDto, AttemptResumeDto, AttemptSubmitResultDto, AutosaveRequestDto, FlagRequestDto, SubmitFinalDto, FinalAnswerSubmission, AttemptSummaryDto | IExamService, IAttemptService | ExamService, AttemptService | CreateExamValidator |
| Questions    | QuestionDto, CreateQuestionDto, QuestionAttachmentDto, CreateAttachmentDto | IQuestionService | QuestionService | CreateQuestionValidator, CreateAttachmentValidator |
| TestBanks    | TestBankDto, TopicDto, CreateTestBankDto, UpdateTestBankDto, CreateTopicDto, UpdateTopicDto | ITestBankService, ITopicService | TestBankService, TopicService | CreateTestBankValidator, CreateTopicValidator |
| Experts      | ExpertDto | IExpertService | ExpertService | — |
| Reports      | ExamReportDto, TopicBreakdownDto, ReportQueryResult, FlaggedQuestionDto | IReportService | ReportService | — |
| Payments     | PaymentInitRequestDto, WebhookRequestDto, PaymentInitiateResultDto, PaymentDto | IPaymentService | PaymentService | InitiatePaymentValidator |
| Coupons      | CouponDto, CreateCouponDto, CouponValidateRequestDto, CouponValidateResultDto | ICouponService | CouponService | CreateCouponValidator |
| Notifications| SendNotificationDto, NotificationDto | INotificationService | NotificationService | — |
| Admin        | AuditLogDto, UserManagementDto, UpdateUserStatusDto | IAdminService | AdminService | — |

### Key Business Logic Implemented
- **Auth:** Registration (creates User + Candidate/Expert profile), Login with status check
- **Exam:** Random question selection per topic on start, scoring on submit, Linear/Free navigation
- **Payments:** Initiate with optional coupon validation, webhook HMAC verification, idempotent processing
- **Reports:** Pre-generated immutable reports with per-topic breakdown and recommendations
- **Coupons:** Admin CRUD, atomic usage counting (`UPDATE ... SET count = count + 1 WHERE count < max`), expiry/limit validation, SiteWide/TestBank/Exam applicability targeting
- **Notifications:** Bulk send to all candidates or individual users, read tracking
- **Admin:** User management with status changes, audit log viewing with filters

### NuGet Packages Added to Application Layer
- `FluentValidation.AspNetCore` v11.3.1
- `BCrypt.Net-Next` v4.2.0
- `Hangfire.Core` v1.8.17

---

## Phase 4 — Controllers (100% Complete)

### ✅ Phase 3.5 — Infrastructure Remediation (Complete)
- 22 entities, 10 enums, 19 repository interfaces, 2 service interfaces
- 14 service interfaces + implementations, 42 DTOs, 11 validators, Result model, Common interfaces
- `ApplicationDbContext` with 22 DbSets, snake_case naming, 21 configs, 9 CHECK constraints
- `BaseRepository<T>` + **18 repository implementations**
- RedisSessionService (real IDatabase), CouponRepository (atomic SQL), Hangfire (PostgreSQL)
- EF Core migration `20260603035701_InitialCreate` (22 tables, FKs, CHECK constraints, indexes)

### ✅ Phase 4 Batch 1 — Auth & Candidate (Complete)
- `AuthController` — 5 endpoints, `CandidateController` — 3 endpoints
- `ApiException` + `GlobalExceptionHandler` for 401/403/404/409/422/429
- `ApiResponse<T>` success envelope, JWT auth + Rate limiting
- `CurrentUserService` + `ClaimsPrincipalExtensions`

### ✅ Phase 4 Batch 2 — TestBank/Topic/Question (Complete)
- `TestBankController` (6), `TopicController` (5), `QuestionController` (7) endpoints
- DTOs + validators for test banks, topics, attachments
- `ITopicService` / `TopicService`, updated `ITestBankService` / `IQuestionService`
- `IQuestionAttachmentRepository` / `QuestionAttachmentRepository`

### ✅ Phase 4 Batch 3 — Core Exam Engine (Complete)
- **ExamController** — 8 endpoints (list published, get detail, create, update, publish, archive, delete, list attempts)
- **AttemptController** — 6 endpoints (start, resume, autosave, flag, submit, abandon)
- **ReportController** — 1 endpoint (get report with generating state)
- **New service:** `IAttemptService` / `AttemptService` — full attempt lifecycle with Redis integration
- **Updated services:** `IExamService` / `ExamService` (CRUD, publish, archive, delete, attempts list), `IReportService` / `ReportService` (generating state handling, role-based access)
- **Redis integration:** `Start` initializes `exam_session:{attemptId}` with timer; `Autosave` stores answers in `exam_autosave:{attemptId}`; `Resume` reads from Redis with PostgreSQL fallback; `Submit` and `Abandon` clean up Redis keys
- **Navigation rules:** `Autosave` validates Linear nav (no skipping ahead) vs Free nav (any order)
- **Hangfire job:** `Submit` enqueues `IReportService.GenerateReportAsync` via `IBackgroundJobClient` after saving attempt as Completed
- **202 Accepted:** Submit returns 202 with `reportStatus: "generating"`; Report endpoint returns 202 with `estimatedWaitSeconds` when report is not yet generated
- **Role enforcement:** Candidate only for start/resume/autosave/flag/submit; Admin only for publish/archive/abandon; Admin+Expert for exam CRUD + list attempts
- **New DTOs:** `AttemptStartDto`, `AttemptResumeDto`, `AttemptSubmitResultDto`, `AutosaveRequestDto`, `FlagRequestDto`, `SubmitFinalDto`, `FinalAnswerSubmission`, `ExamListItemDto`, `ExamDetailDto`, `AttemptSummaryDto`, `ReportQueryResult`, `FlaggedQuestionDto`
- **New NuGet:** `Hangfire.Core` 1.8.17 added to Application layer for `IBackgroundJobClient`
- **Full solution builds with 0 errors, 0 warnings**

### ✅ Phase 4 Batch 4 — Payments, Coupons, Experts, Admin, Notifications (Complete)
- **PaymentController** — 4 endpoints (initiate, webhook, my history, get by id)
- **CouponController** — 6 endpoints (list, get by id, validate, create, update, delete)
- **ExpertController** — 4 endpoints (list, get by id, my profile, verify)
- **AdminController** — 7 endpoints (users, user by id, update status, attempts, payments, audit logs)
- **NotificationController** — 4 endpoints (list, mark read, mark all read, send)
- **Services:** `IPaymentService` / `PaymentService`, `ICouponService` / `CouponService`, `IExpertService` / `ExpertService`, `IAdminService` / `AdminService`, `INotificationService` / `NotificationService`
- **Webhook security:** HMAC-SHA256 signature verification + idempotency via payment status + hyperpay_id check
- **Atomic coupon increment:** Raw SQL `UPDATE coupon SET current_usage_count = current_usage_count + 1 WHERE id = @id AND current_usage_count < max_total_uses` with row-count guard
- **Full solution builds with 0 errors, 0 warnings**

### Council Review — 4 Critical Flaws, All Fixed
| ID   | Finding                              | Fix                                     |
|------|--------------------------------------|-----------------------------------------|
| CF-1 | IMemoryCache instead of real Redis   | Rewrote RedisSessionService → IDatabase |
| CF-2 | No background job infrastructure     | Hangfire + PostgreSQL storage installed |
| CF-3 | TOCTOU race on coupon increment      | Atomic SQL UPDATE, row-count check      |
| CF-4 | No DB-level enum validation          | 9 CHECK constraints on string columns   |

### ✅ Phase 4.6 — Secure Multi-Environment Configuration (Complete)
- `.gitignore` — blocks `.env`, `appsettings.Development.json`, `appsettings.Test.json`, User Secrets
- `.env.example` — placeholder variables committed to Git
- `appsettings.json` — base config with empty connection strings
- `appsettings.Development.json` — placeholder values (`YOUR_LOCAL_DB_PASSWORD`)
- `appsettings.Test.json` — separate DB name `proexam_test` on port `5433`
- `appsettings.Production.json` — ZERO credentials, explicit security comment
- `launchSettings.json` — only sets `ASPNETCORE_ENVIRONMENT`, no credentials
- `docker-compose.yml` — uses `.env` variables, separate `postgres-test` container on port `5433`
- `.NET User Secrets` — initialized with Dev connection strings
- `Program.cs` — fail-fast validation for Staging/Production; migration guard (auto-migrate only Dev/Test)

### Outstanding Work Items
- Phase 5: Unit & Integration Tests
- Angular frontend
