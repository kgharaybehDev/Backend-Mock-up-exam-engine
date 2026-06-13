# ProExam Simulator — Backend Architecture & Folder Structure

**Version:** 1.0 | **Author:** Karam Khalid | **Stack:** .NET 8 Web API + PostgreSQL + Clean Architecture

---

## Overview

The backend follows **Clean Architecture** with four distinct layers. Dependencies always point **inward** — the API layer depends on Application, Application depends on Domain, and nothing depends on Infrastructure directly.

```
ProExam.API          → Entry point (Controllers, Middleware, Config)
ProExam.Application  → Business Logic (Services, Use Cases, DTOs)
ProExam.Domain       → Core Entities & Interfaces (no dependencies)
ProExam.Infrastructure → Database, External Services (EF Core, HyperPay, Email)
```

---

## Full Folder Structure

```
Backend-Mock-up-exam-engine/
│
├── ProExam.API/                          # Layer 1: API (Entry Point)
│   ├── Controllers/
│   │   ├── AuthController.cs
│   │   ├── CandidateController.cs
│   │   ├── ExamController.cs
│   │   ├── ExpertController.cs
│   │   ├── ResultController.cs
│   │   ├── PaymentController.cs
│   │   └── NotificationController.cs
│   ├── Middleware/
│   │   ├── GlobalExceptionHandler.cs     # Returns ProblemDetails on errors
│   │   └── JwtMiddleware.cs
│   ├── Extensions/
│   │   └── ServiceCollectionExtensions.cs
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   └── Program.cs
│
├── ProExam.Application/                  # Layer 2: Business Logic
│   ├── Common/
│   │   ├── Interfaces/
│   │   │   ├── ICurrentUserService.cs
│   │   │   └── IDateTimeService.cs
│   │   └── Models/
│   │       └── Result.cs                 # Generic result wrapper
│   ├── Auth/
│   │   ├── DTOs/
│   │   │   ├── LoginRequestDto.cs
│   │   │   ├── LoginResponseDto.cs
│   │   │   └── RegisterRequestDto.cs
│   │   ├── Interfaces/
│   │   │   └── IAuthService.cs
│   │   └── Services/
│   │       └── AuthService.cs
│   ├── Candidates/
│   │   ├── DTOs/
│   │   │   ├── CandidateDto.cs
│   │   │   └── UpdateCandidateDto.cs
│   │   ├── Interfaces/
│   │   │   └── ICandidateService.cs
│   │   └── Services/
│   │       └── CandidateService.cs
│   ├── Exams/
│   │   ├── DTOs/
│   │   │   ├── ExamDto.cs
│   │   │   ├── CreateExamDto.cs
│   │   │   ├── QuestionDto.cs
│   │   │   └── SubmitExamDto.cs
│   │   ├── Interfaces/
│   │   │   └── IExamService.cs
│   │   └── Services/
│   │       └── ExamService.cs
│   ├── Experts/
│   │   ├── DTOs/
│   │   │   ├── ExpertDto.cs
│   │   │   └── CreateQuestionDto.cs
│   │   ├── Interfaces/
│   │   │   └── IExpertService.cs
│   │   └── Services/
│   │       └── ExpertService.cs
│   ├── Results/
│   │   ├── DTOs/
│   │   │   ├── ExamResultDto.cs
│   │   │   └── DiagnosticReportDto.cs
│   │   ├── Interfaces/
│   │   │   └── IResultService.cs
│   │   └── Services/
│   │       └── ResultService.cs
│   ├── Payments/
│   │   ├── DTOs/
│   │   │   ├── InitiatePaymentDto.cs
│   │   │   └── PaymentWebhookDto.cs
│   │   ├── Interfaces/
│   │   │   └── IPaymentService.cs
│   │   └── Services/
│   │       └── PaymentService.cs
│   └── Notifications/
│       ├── DTOs/
│       │   └── SendNotificationDto.cs
│       ├── Interfaces/
│       │   └── INotificationService.cs
│       └── Services/
│           └── NotificationService.cs
│
├── ProExam.Domain/                       # Layer 3: Core Domain (No Dependencies)
│   ├── Entities/
│   │   ├── User.cs                       # Base user entity
│   │   ├── Candidate.cs
│   │   ├── Expert.cs
│   │   ├── Exam.cs
│   │   ├── Question.cs
│   │   ├── Answer.cs
│   │   ├── ExamResult.cs
│   │   ├── AttemptHistory.cs
│   │   ├── Payment.cs
│   │   └── Feedback.cs
│   ├── Enums/
│   │   ├── UserRole.cs                   # Admin, Expert, Candidate
│   │   ├── ExamStatus.cs                 # Draft, Published, Archived
│   │   └── PaymentStatus.cs              # Pending, Completed, Failed
│   └── Interfaces/
│       ├── Repositories/
│       │   ├── IBaseRepository.cs        # Generic CRUD interface
│       │   ├── ICandidateRepository.cs
│       │   ├── IExamRepository.cs
│       │   ├── IQuestionRepository.cs
│       │   ├── IExamResultRepository.cs
│       │   └── IPaymentRepository.cs
│       └── Services/
│           └── IEmailService.cs
│
└── ProExam.Infrastructure/               # Layer 4: Technical Implementation
    ├── Persistence/
    │   ├── ApplicationDbContext.cs        # EF Core DbContext
    │   ├── Configurations/               # EF Core entity configurations
    │   │   ├── CandidateConfiguration.cs
    │   │   ├── ExamConfiguration.cs
    │   │   └── QuestionConfiguration.cs
    │   ├── Repositories/                 # Concrete implementations
    │   │   ├── BaseRepository.cs
    │   │   ├── CandidateRepository.cs
    │   │   ├── ExamRepository.cs
    │   │   ├── QuestionRepository.cs
    │   │   ├── ExamResultRepository.cs
    │   │   └── PaymentRepository.cs
    │   └── Migrations/                   # EF Core auto-generated migrations
    ├── ExternalServices/
    │   ├── HyperPay/
    │   │   ├── HyperPayService.cs        # Payment gateway integration
    │   │   └── HyperPayOptions.cs        # Config (API keys, URLs)
    │   └── Email/
    │       ├── EmailService.cs           # SMTP / SendGrid integration
    │       └── EmailOptions.cs
    └── DependencyInjection.cs            # Registers all Infrastructure services
```

---

## Key Principles & Rules for AI Agent

### Layer Dependencies (STRICT — Never Violate)
- **Domain** → No dependencies on any other layer
- **Application** → Depends only on Domain (via interfaces)
- **Infrastructure** → Depends on Application and Domain
- **API** → Depends on Application only (never Infrastructure directly)

### Naming Conventions
| Element | Convention | Example |
|---|---|---|
| Classes, Methods, Public Properties | PascalCase | `ExamService`, `GetById` |
| Private Fields | _camelCase | `_dbContext`, `_examRepo` |
| DTOs | Suffix with `Dto` | `ExamResultDto` |
| Interfaces | Prefix with `I` | `IExamService` |
| DB Tables (PostgreSQL) | snake_case | `exam_results`, `candidate_id` |

### Development Order (API-First Rule)
1. Define Domain Entity
2. Create Repository Interface in Domain
3. Create DTO in Application
4. Create Service Interface in Application
5. Implement Service in Application
6. Implement Repository in Infrastructure
7. Create Controller in API
8. Write xUnit Tests for Service

---

## NuGet Packages Required

### ProExam.API
- `Microsoft.AspNetCore.Authentication.JwtBearer`
- `Swashbuckle.AspNetCore` (Swagger)

### ProExam.Application
- `FluentValidation.AspNetCore`
- `AutoMapper`

### ProExam.Infrastructure
- `Microsoft.EntityFrameworkCore`
- `Npgsql.EntityFrameworkCore.PostgreSQL`
- `Microsoft.EntityFrameworkCore.Tools`

---

## First Prompt for AI Agent

Use this prompt to initialize the project skeleton:

```
I am building ProExam Simulator — a nursing exam prep SaaS for Qatar and UAE.
Tech Stack: .NET 8 Web API, PostgreSQL, Entity Framework Core, Clean Architecture.

Your task is to scaffold the complete project skeleton based on this structure:
[paste folder structure above]

Rules you MUST follow:
1. Do NOT make any architectural decisions on your own. If something is unclear, STOP and ask.
2. Do NOT modify any file that already exists without explicit approval.
3. Follow PascalCase for classes/methods, _camelCase for private fields.
4. Every class must include XML documentation comments.
5. Create empty placeholder files with the correct namespace and class/interface definition only.
6. Do NOT add any business logic — structure only.
7. After scaffolding, list every file created and wait for approval before proceeding.

Start with: ProExam.Domain layer only. Do not move to Application until I approve.
```
