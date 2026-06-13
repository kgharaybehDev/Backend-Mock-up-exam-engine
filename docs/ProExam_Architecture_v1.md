# ProExam Simulator — Complete Backend Architecture Document

**Version:** 2.0 | **Author:** Karam Khalid | **Status:** Approved for Development
**Stack:** .NET 8 Web API · Angular · PostgreSQL · Redis · Clean Architecture

---

## Table of Contents

1. Executive Summary
2. Architecture Overview
3. Technology Stack
4. Clean Architecture — Layer Structure
5. Full Folder Structure
6. Complete Entity Model (20 Entities)
7. Entity Relationship Overview (ASCII ERD)
8. Detailed Relationship Descriptions
9. Business Rules & Constraints
10. Redis Session Architecture
11. Background Jobs & Async Processing
12. Security & Access Control
13. Scalability & Performance Strategy
14. Use Case Flow: Sarah Takes an Exam
15. API Layer — Controllers & Endpoints
16. Naming Conventions & Development Rules
17. NuGet Packages Required
18. AI Agent Ruleset & First Prompt

---

## 1. Executive Summary

ProExam Simulator is a web-based SaaS platform for professional licensing exam preparation,
initially targeting nursing certification candidates in Qatar and UAE. The system allows
candidates to take realistic, timed simulated exams drawn randomly from expert-curated test
banks, and receive detailed diagnostic reports pinpointing their weaknesses.

**North Star Metric:** Number of completed simulated exam attempts per month.

---

## 2. Architecture Overview

The backend follows **Clean Architecture** with four distinct project layers. Dependencies
always point **inward** — outer layers depend on inner layers, never the reverse.

```
┌─────────────────────────────────────────────────┐
│                  ProExam.API                    │  ← HTTP Entry Point
│         Controllers · Middleware · Config       │
└──────────────────────┬──────────────────────────┘
                       │ depends on
┌──────────────────────▼──────────────────────────┐
│              ProExam.Application                │  ← Business Logic
│         Services · DTOs · Use Cases             │
└──────────────────────┬──────────────────────────┘
                       │ depends on
┌──────────────────────▼──────────────────────────┐
│                ProExam.Domain                   │  ← Core (No Dependencies)
│         Entities · Interfaces · Enums           │
└──────────────────────▲──────────────────────────┘
                       │ implements
┌──────────────────────┴──────────────────────────┐
│             ProExam.Infrastructure              │  ← Technical Details
│    EF Core · PostgreSQL · Redis · HyperPay      │
└─────────────────────────────────────────────────┘
```

**Layer Dependency Rules (NEVER VIOLATE):**
- Domain      → Zero dependencies on any other layer
- Application → Depends only on Domain (via interfaces)
- Infrastructure → Implements Domain interfaces; depends on Domain + Application
- API         → Depends on Application only; never references Infrastructure directly

---

## 3. Technology Stack

| Component        | Technology                          | Purpose                                 |
|------------------|-------------------------------------|-----------------------------------------|
| Backend API      | .NET 8 Web API                      | REST API, business logic                |
| Frontend         | Angular (latest)                    | SPA candidate/expert/admin portals      |
| Primary Database | PostgreSQL                          | Persistent relational data storage      |
| Session Cache    | Redis                               | Active exam session state, autosave     |
| ORM              | Entity Framework Core               | Database access, migrations             |
| Auth             | JWT Bearer Tokens                   | Stateless authentication                |
| Payment Gateway  | HyperPay                            | Payment processing (Qatar/UAE)          |
| Email            | SMTP / SendGrid                     | Notifications and results               |
| Background Jobs  | Hangfire or .NET BackgroundService  | Report generation, async tasks          |
| Documentation    | Swagger / OpenAPI                   | API documentation                       |

---

## 4. Clean Architecture — Layer Responsibilities

### ProExam.Domain (Core — No Dependencies)
- Entity definitions (POCO classes)
- Repository interfaces (IBaseRepository, ICandidateRepository, etc.)
- Domain enums (UserRole, ExamStatus, PaymentStatus, NavigationType, etc.)
- No business logic, no EF Core, no external references

### ProExam.Application (Business Logic)
- Service interfaces and implementations (IExamService, ExamService, etc.)
- DTOs for API request/response contracts
- Validation logic (FluentValidation)
- Orchestration of domain entities
- Background job definitions

### ProExam.Infrastructure (Technical Implementation)
- EF Core DbContext and entity configurations
- Repository implementations
- Redis session service implementation
- HyperPay payment service
- Email service
- Dependency injection registration

### ProExam.API (Entry Point)
- Controllers (HTTP request handling, DTO mapping)
- Middleware (JWT, Global Exception Handler)
- Configuration (appsettings, Program.cs)
- Swagger setup

---

## 5. Full Folder Structure

```
Backend-Mock-up-exam-engine/
│
├── ProExam.API/
│   ├── Controllers/
│   │   ├── AuthController.cs
│   │   ├── CandidateController.cs
│   │   ├── ExamController.cs
│   │   ├── ExpertController.cs
│   │   ├── QuestionController.cs
│   │   ├── PaymentController.cs
│   │   ├── CouponController.cs           # Admin-only
│   │   ├── AdminController.cs            # Admin-only
│   │   ├── ReportController.cs
│   │   └── NotificationController.cs
│   ├── Middleware/
│   │   ├── GlobalExceptionHandler.cs     # Returns ProblemDetails
│   │   └── JwtMiddleware.cs
│   ├── Extensions/
│   │   └── ServiceCollectionExtensions.cs
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   └── Program.cs
│
├── ProExam.Application/
│   ├── Common/
│   │   ├── Interfaces/
│   │   │   ├── ICurrentUserService.cs
│   │   │   ├── IDateTimeService.cs
│   │   │   └── IRedisSessionService.cs
│   │   └── Models/
│   │       └── Result.cs
│   ├── Auth/
│   │   ├── DTOs/
│   │   │   ├── LoginRequestDto.cs
│   │   │   ├── LoginResponseDto.cs
│   │   │   └── RegisterRequestDto.cs
│   │   ├── Interfaces/IAuthService.cs
│   │   └── Services/AuthService.cs
│   ├── Candidates/
│   │   ├── DTOs/
│   │   │   ├── CandidateDto.cs
│   │   │   └── UpdateCandidateDto.cs
│   │   ├── Interfaces/ICandidateService.cs
│   │   └── Services/CandidateService.cs
│   ├── Exams/
│   │   ├── DTOs/
│   │   │   ├── ExamDto.cs
│   │   │   ├── CreateExamDto.cs
│   │   │   ├── StartExamDto.cs
│   │   │   ├── SubmitExamDto.cs
│   │   │   └── ExamCompositionDto.cs
│   │   ├── Interfaces/IExamService.cs
│   │   └── Services/ExamService.cs
│   ├── Questions/
│   │   ├── DTOs/
│   │   │   ├── QuestionDto.cs
│   │   │   ├── CreateQuestionDto.cs
│   │   │   └── QuestionAttachmentDto.cs
│   │   ├── Interfaces/IQuestionService.cs
│   │   └── Services/QuestionService.cs
│   ├── TestBanks/
│   │   ├── DTOs/
│   │   │   ├── TestBankDto.cs
│   │   │   └── TopicDto.cs
│   │   ├── Interfaces/ITestBankService.cs
│   │   └── Services/TestBankService.cs
│   ├── Experts/
│   │   ├── DTOs/ExpertDto.cs
│   │   ├── Interfaces/IExpertService.cs
│   │   └── Services/ExpertService.cs
│   ├── Reports/
│   │   ├── DTOs/
│   │   │   ├── ExamReportDto.cs
│   │   │   └── TopicBreakdownDto.cs
│   │   ├── Interfaces/IReportService.cs
│   │   └── Services/ReportService.cs
│   ├── Payments/
│   │   ├── DTOs/
│   │   │   ├── InitiatePaymentDto.cs
│   │   │   └── PaymentWebhookDto.cs
│   │   ├── Interfaces/IPaymentService.cs
│   │   └── Services/PaymentService.cs
│   ├── Coupons/
│   │   ├── DTOs/
│   │   │   ├── CouponDto.cs
│   │   │   └── CreateCouponDto.cs
│   │   ├── Interfaces/ICouponService.cs
│   │   └── Services/CouponService.cs
│   ├── Notifications/
│   │   ├── DTOs/SendNotificationDto.cs
│   │   ├── Interfaces/INotificationService.cs
│   │   └── Services/NotificationService.cs
│   └── Admin/
│       ├── DTOs/
│       │   ├── AuditLogDto.cs
│       │   └── UserManagementDto.cs
│       ├── Interfaces/IAdminService.cs
│       └── Services/AdminService.cs
│
├── ProExam.Domain/
│   ├── Entities/
│   │   ├── User.cs
│   │   ├── Candidate.cs
│   │   ├── Expert.cs
│   │   ├── TestBank.cs
│   │   ├── Topic.cs
│   │   ├── Question.cs
│   │   ├── QuestionAnswer.cs
│   │   ├── QuestionAttachment.cs
│   │   ├── Exam.cs
│   │   ├── ExamComposition.cs
│   │   ├── ExamAttempt.cs
│   │   ├── AttemptQuestion.cs
│   │   ├── CandidateAnswer.cs
│   │   ├── ExamReport.cs
│   │   ├── ReportTopicBreakdown.cs
│   │   ├── Coupon.cs
│   │   ├── CouponApplicability.cs
│   │   ├── Payment.cs
│   │   ├── Notification.cs
│   │   ├── AuditLog.cs
│   │   └── Feedback.cs
│   ├── Enums/
│   │   ├── UserRole.cs              # Admin, Expert, Candidate
│   │   ├── AccountStatus.cs         # Active, Disabled, Suspended
│   │   ├── ExamStatus.cs            # Draft, Published, Archived
│   │   ├── NavigationType.cs        # Linear, Free
│   │   ├── AttemptStatus.cs         # InProgress, Completed, Abandoned
│   │   ├── PaymentStatus.cs         # Pending, Completed, Failed
│   │   ├── DiscountType.cs          # Percentage, FixedAmount
│   │   ├── CouponTargetType.cs      # Exam, TestBank, SiteWide
│   │   ├── AttachmentFileType.cs    # Image, PDF, Video
│   │   └── NotificationType.cs      # Result, Reminder, Marketing
│   └── Interfaces/
│       ├── Repositories/
│       │   ├── IBaseRepository.cs
│       │   ├── IUserRepository.cs
│       │   ├── ICandidateRepository.cs
│       │   ├── IExpertRepository.cs
│       │   ├── ITestBankRepository.cs
│       │   ├── ITopicRepository.cs
│       │   ├── IQuestionRepository.cs
│       │   ├── IExamRepository.cs
│       │   ├── IExamAttemptRepository.cs
│       │   ├── IAttemptQuestionRepository.cs
│       │   ├── IExamReportRepository.cs
│       │   ├── ICouponRepository.cs
│       │   ├── IPaymentRepository.cs
│       │   └── IAuditLogRepository.cs
│       └── Services/
│           ├── IEmailService.cs
│           └── IRedisService.cs
│
└── ProExam.Infrastructure/
    ├── Persistence/
    │   ├── ApplicationDbContext.cs
    │   ├── Configurations/
    │   │   ├── UserConfiguration.cs
    │   │   ├── CandidateConfiguration.cs
    │   │   ├── ExpertConfiguration.cs
    │   │   ├── TestBankConfiguration.cs
    │   │   ├── TopicConfiguration.cs
    │   │   ├── QuestionConfiguration.cs
    │   │   ├── ExamConfiguration.cs
    │   │   ├── ExamAttemptConfiguration.cs
    │   │   ├── AttemptQuestionConfiguration.cs
    │   │   ├── ExamReportConfiguration.cs
    │   │   ├── CouponConfiguration.cs
    │   │   └── PaymentConfiguration.cs
    │   ├── Repositories/
    │   │   ├── BaseRepository.cs
    │   │   ├── UserRepository.cs
    │   │   ├── CandidateRepository.cs
    │   │   ├── ExpertRepository.cs
    │   │   ├── TestBankRepository.cs
    │   │   ├── TopicRepository.cs
    │   │   ├── QuestionRepository.cs
    │   │   ├── ExamRepository.cs
    │   │   ├── ExamAttemptRepository.cs
    │   │   ├── AttemptQuestionRepository.cs
    │   │   ├── ExamReportRepository.cs
    │   │   ├── CouponRepository.cs
    │   │   ├── PaymentRepository.cs
    │   │   └── AuditLogRepository.cs
    │   └── Migrations/
    ├── Cache/
    │   └── RedisSessionService.cs
    ├── ExternalServices/
    │   ├── HyperPay/
    │   │   ├── HyperPayService.cs
    │   │   └── HyperPayOptions.cs
    │   ├── Email/
    │   │   ├── EmailService.cs
    │   │   └── EmailOptions.cs
    │   └── BackgroundJobs/
    │       ├── ReportGenerationJob.cs
    │       ├── NotificationDispatchJob.cs
    │       └── CouponUsageJob.cs
    └── DependencyInjection.cs
```

---

## 6. Complete Entity Model (20 Entities)

---

### USER
Base identity record for all system users.

| Field           | Type      | Constraints            | Notes                          |
|-----------------|-----------|------------------------|--------------------------------|
| id              | UUID      | PK                     | Auto-generated                 |
| email           | VARCHAR   | NOT NULL, UNIQUE       | Login identifier               |
| password_hash   | VARCHAR   | NOT NULL               | Bcrypt hashed                  |
| first_name      | VARCHAR   | NOT NULL               |                                |
| last_name       | VARCHAR   | NOT NULL               |                                |
| account_status  | ENUM      | NOT NULL, DEFAULT Active | Active, Disabled, Suspended   |
| role_id         | INT       | FK → USER_ROLE         |                                |
| last_login      | TIMESTAMP | NULLABLE               | Updated on each login          |
| last_logout     | TIMESTAMP | NULLABLE               | Updated on each logout         |
| created_at      | TIMESTAMP | NOT NULL, DEFAULT NOW  |                                |

**Business Rules:**
- Only admins can modify account_status
- Disabled/Suspended users cannot log in or take exams
- Email must be verified before first exam attempt

---

### USER_ROLE
Defines permission levels in the system.

| Field       | Type    | Constraints  | Notes                          |
|-------------|---------|--------------|--------------------------------|
| id          | INT     | PK           | Seeded: 1=Admin, 2=Expert, 3=Candidate |
| name        | VARCHAR | NOT NULL     | Admin, Expert, Candidate       |
| description | VARCHAR | NULLABLE     |                                |

---

### CANDIDATE
Extends USER for exam takers.

| Field                | Type      | Constraints       | Notes                        |
|----------------------|-----------|-------------------|------------------------------|
| id                   | UUID      | PK                |                              |
| user_id              | UUID      | FK → USER, UNIQUE |                              |
| specialization       | VARCHAR   | NULLABLE          | e.g. Nursing, Engineering    |
| certification_target | VARCHAR   | NULLABLE          | Target certification name    |
| country              | VARCHAR   | NOT NULL          | Qatar, UAE, etc.             |
| created_at           | TIMESTAMP | NOT NULL          |                              |

---

### EXPERT
Extends USER for content creators.

| Field           | Type      | Constraints       | Notes                          |
|-----------------|-----------|-------------------|--------------------------------|
| id              | UUID      | PK                |                                |
| user_id         | UUID      | FK → USER, UNIQUE |                                |
| expertise_areas | TEXT      | NULLABLE          | Comma-separated or JSON array  |
| qualifications  | TEXT      | NULLABLE          | Professional credentials       |
| is_verified     | BOOLEAN   | NOT NULL, DEFAULT FALSE | Admin must verify        |
| created_at      | TIMESTAMP | NOT NULL          |                                |

---

### TEST_BANK
A pool of questions for a specific certification and country.

| Field             | Type      | Constraints | Notes                           |
|-------------------|-----------|-------------|---------------------------------|
| id                | UUID      | PK          |                                 |
| name              | VARCHAR   | NOT NULL    | e.g. "Qatar Nursing NCLEX"      |
| country           | VARCHAR   | NOT NULL    | Qatar, UAE, USA, Jordan, etc.   |
| certification_type| VARCHAR   | NOT NULL    | Nursing, Engineering, etc.      |
| description       | TEXT      | NULLABLE    |                                 |
| created_by        | UUID      | FK → EXPERT |                                 |
| created_at        | TIMESTAMP | NOT NULL    |                                 |

---

### TOPIC
A subject area within a test bank containing a pool of questions.

| Field          | Type      | Constraints        | Notes                            |
|----------------|-----------|--------------------|----------------------------------|
| id             | UUID      | PK                 |                                  |
| test_bank_id   | UUID      | FK → TEST_BANK     |                                  |
| name           | VARCHAR   | NOT NULL           | e.g. "General Nursing", "Pediatrics" |
| description    | TEXT      | NULLABLE           |                                  |
| total_questions| INT       | NOT NULL, DEFAULT 0| Cached count; update on insert   |

---

### QUESTION
A single exam question belonging to a topic. Reusable across multiple exams.

| Field           | Type      | Constraints    | Notes                              |
|-----------------|-----------|----------------|------------------------------------|
| id              | UUID      | PK             |                                    |
| topic_id        | UUID      | FK → TOPIC     |                                    |
| expert_id       | UUID      | FK → EXPERT    | Question author                    |
| body            | TEXT      | NOT NULL       | Question text (HTML supported)     |
| difficulty_level| INT       | NOT NULL       | 1=Easy, 2=Medium, 3=Hard           |
| created_at      | TIMESTAMP | NOT NULL       |                                    |

**Business Rules:**
- Questions are reusable; never deleted if referenced in a completed attempt
- Soft-delete via status field if question needs to be retired

---

### QUESTION_ANSWER
The correct answer and explanation for a question, created by the expert.

| Field       | Type    | Constraints        | Notes                          |
|-------------|---------|--------------------|--------------------------------|
| id          | UUID    | PK                 |                                |
| question_id | UUID    | FK → QUESTION      |                                |
| expert_id   | UUID    | FK → EXPERT        | Who wrote the answer           |
| correct_answer | TEXT | NOT NULL           | The correct answer text        |
| explanation | TEXT    | NULLABLE           | Explanation shown after exam   |

---

### QUESTION_ATTACHMENT
Optional file attachments for a question (images, PDFs, videos).

| Field         | Type    | Constraints      | Notes                              |
|---------------|---------|------------------|------------------------------------|
| id            | UUID    | PK               |                                    |
| question_id   | UUID    | FK → QUESTION    |                                    |
| file_path_url | VARCHAR | NOT NULL         | Cloud storage URL                  |
| file_type     | ENUM    | NOT NULL         | Image, PDF, Video                  |
| display_order | INT     | NOT NULL         | Rendering order (1, 2, 3…)         |
| alt_text      | VARCHAR | NULLABLE         | Accessibility description          |
| language_code | VARCHAR | NULLABLE, DEFAULT 'en' | en, ar, etc. for multilingual |

---

### CANDIDATE_ANSWER
What a candidate actually submitted for a question during an attempt.

| Field               | Type      | Constraints              | Notes                          |
|---------------------|-----------|--------------------------|--------------------------------|
| id                  | UUID      | PK                       |                                |
| attempt_question_id | UUID      | FK → ATTEMPT_QUESTION    |                                |
| answer_text         | TEXT      | NULLABLE                 | Null if question was skipped   |
| is_correct          | BOOLEAN   | NOT NULL                 | Computed on submission         |
| submitted_at        | TIMESTAMP | NOT NULL                 |                                |

---

### EXAM
A published exam that candidates can purchase and take.

| Field           | Type      | Constraints       | Notes                               |
|-----------------|-----------|-------------------|-------------------------------------|
| id              | UUID      | PK                |                                     |
| test_bank_id    | UUID      | FK → TEST_BANK    |                                     |
| expert_id       | UUID      | FK → EXPERT       | Exam creator                        |
| title           | VARCHAR   | NOT NULL          |                                     |
| description     | TEXT      | NULLABLE          |                                     |
| notes           | TEXT      | NULLABLE          | Instructions shown before exam starts |
| duration_minutes| INT       | NOT NULL          | Total exam time limit               |
| pass_score      | INT       | NOT NULL          | Minimum % to pass (e.g. 70)         |
| navigation_type | ENUM      | NOT NULL          | Linear (forward only) or Free       |
| status          | ENUM      | NOT NULL, DEFAULT Draft | Draft, Published, Archived    |
| price           | DECIMAL   | NOT NULL          | Exam price in local currency        |
| created_at      | TIMESTAMP | NOT NULL          |                                     |

---

### EXAM_COMPOSITION
Defines how many questions to randomly select from each topic for this exam.

| Field          | Type | Constraints     | Notes                                    |
|----------------|------|-----------------|------------------------------------------|
| id             | UUID | PK              |                                          |
| exam_id        | UUID | FK → EXAM       |                                          |
| topic_id       | UUID | FK → TOPIC      |                                          |
| question_count | INT  | NOT NULL        | e.g. 20 from "General Nursing"           |

**Business Rules:**
- Sum of all question_counts for an exam = total exam questions
- System randomly selects question_count questions from TOPIC pool at attempt start
- Questions selected must not repeat within the same attempt

---

### EXAM_ATTEMPT
One candidate's single sitting of a specific exam.

| Field             | Type      | Constraints          | Notes                               |
|-------------------|-----------|----------------------|-------------------------------------|
| id                | UUID      | PK                   |                                     |
| candidate_id      | UUID      | FK → CANDIDATE       |                                     |
| exam_id           | UUID      | FK → EXAM            |                                     |
| score             | INT       | NULLABLE             | Populated on completion             |
| passed            | BOOLEAN   | NULLABLE             | Populated on completion             |
| total_time_seconds| INT       | NULLABLE             | Populated on completion             |
| status            | ENUM      | NOT NULL, DEFAULT InProgress | InProgress, Completed, Abandoned |
| started_at        | TIMESTAMP | NOT NULL             |                                     |
| completed_at      | TIMESTAMP | NULLABLE             | Null until submitted                |

---

### ATTEMPT_QUESTION
One question within a candidate's exam attempt. Immutable once submitted.

| Field               | Type    | Constraints           | Notes                              |
|---------------------|---------|-----------------------|------------------------------------|
| id                  | UUID    | PK                    |                                    |
| exam_attempt_id     | UUID    | FK → EXAM_ATTEMPT     |                                    |
| question_id         | UUID    | FK → QUESTION         |                                    |
| candidate_answer_id | UUID    | FK → CANDIDATE_ANSWER, NULLABLE | Null if unanswered        |
| order_index         | INT     | NOT NULL              | Position in exam (1, 2, 3…)        |
| time_spent_seconds  | INT     | NOT NULL, DEFAULT 0   | Time on this question              |
| is_correct          | BOOLEAN | NULLABLE              | Populated on submission            |
| is_flagged          | BOOLEAN | NOT NULL, DEFAULT FALSE | Candidate flagged for review     |

---

### EXAM_REPORT
Pre-generated aggregate report produced by background job after attempt completion.
Immutable historical record — never recalculated after generation.

| Field            | Type      | Constraints          | Notes                               |
|------------------|-----------|----------------------|-------------------------------------|
| id               | UUID      | PK                   |                                     |
| exam_attempt_id  | UUID      | FK → EXAM_ATTEMPT, UNIQUE |                               |
| candidate_id     | UUID      | FK → CANDIDATE       |                                     |
| flagged_questions| JSONB     | NULLABLE             | Array of flagged question IDs       |
| recommendations  | JSONB     | NULLABLE             | AI-generated or rule-based advice   |
| generated_at     | TIMESTAMP | NOT NULL             |                                     |

---

### REPORT_TOPIC_BREAKDOWN
Per-topic analytics row within an EXAM_REPORT. Enables fast topic-level queries.

| Field              | Type    | Constraints          | Notes                          |
|--------------------|---------|----------------------|--------------------------------|
| id                 | UUID    | PK                   |                                |
| report_id          | UUID    | FK → EXAM_REPORT     |                                |
| topic_id           | UUID    | FK → TOPIC           |                                |
| correct_count      | INT     | NOT NULL             |                                |
| incorrect_count    | INT     | NOT NULL             |                                |
| score_percent      | DECIMAL | NOT NULL             | correct / total × 100          |
| time_spent_seconds | INT     | NOT NULL             | Total time on this topic       |

---

### COUPON
Discount codes managed exclusively by admins.

| Field                  | Type      | Constraints       | Notes                               |
|------------------------|-----------|-------------------|-------------------------------------|
| id                     | UUID      | PK                |                                     |
| created_by             | UUID      | FK → USER (Admin) |                                     |
| code                   | VARCHAR   | NOT NULL, UNIQUE  | 6-8 chars, alphanumeric             |
| description            | VARCHAR   | NULLABLE          | Internal admin note                 |
| discount_type          | ENUM      | NOT NULL          | Percentage, FixedAmount             |
| discount_value         | DECIMAL   | NOT NULL          | % value or fixed currency amount    |
| max_total_uses         | INT       | NOT NULL          | System-wide usage cap               |
| max_uses_per_candidate | INT       | NOT NULL          | Per-user usage cap                  |
| current_usage_count    | INT       | NOT NULL, DEFAULT 0 | Incremented on payment success    |
| expires_at             | TIMESTAMP | NOT NULL          |                                     |
| created_at             | TIMESTAMP | NOT NULL          |                                     |

**Business Rules:**
- Only Admin role can create, edit, or delete coupons
- Coupon validated on every payment attempt (not just once)
- current_usage_count incremented atomically to prevent race conditions
- Expired or maxed-out coupons are rejected at checkout

---

### COUPON_APPLICABILITY
Defines what a coupon applies to. Polymorphic and extensible.

| Field                 | Type    | Constraints        | Notes                                      |
|-----------------------|---------|--------------------|--------------------------------------------|
| id                    | UUID    | PK                 |                                            |
| coupon_id             | UUID    | FK → COUPON        |                                            |
| target_type           | ENUM    | NOT NULL           | Exam, TestBank, SiteWide                   |
| target_id             | UUID    | NULLABLE           | Null when SiteWide; FK to Exam or TestBank |

**Business Rules:**
- Extensible: future target_type values (Country, Category, Specialty, Organization)
  can be added without schema changes
- SiteWide coupons have target_id = NULL

---

### PAYMENT
Financial transaction record. Immutable once completed.

| Field            | Type      | Constraints        | Notes                               |
|------------------|-----------|--------------------|-------------------------------------|
| id               | UUID      | PK                 |                                     |
| candidate_id     | UUID      | FK → CANDIDATE     |                                     |
| exam_id          | UUID      | FK → EXAM          |                                     |
| coupon_id        | UUID      | FK → COUPON, NULLABLE | Null if no coupon applied        |
| amount           | DECIMAL   | NOT NULL           | Final amount charged                |
| discount_applied | DECIMAL   | NOT NULL, DEFAULT 0 |                                    |
| currency         | VARCHAR   | NOT NULL           | SAR, AED, USD, etc.                 |
| status           | ENUM      | NOT NULL           | Pending, Completed, Failed          |
| hyperpay_id      | VARCHAR   | NULLABLE           | HyperPay transaction reference      |
| paid_at          | TIMESTAMP | NULLABLE           | Populated on success                |

**Business Rules:**
- Payment verification via HyperPay server-side webhook only
- Never perform payment verification on the frontend
- Completed payment grants candidate access to the specific exam

---

### NOTIFICATION
System messages sent to users (results, reminders, marketing).

| Field      | Type      | Constraints    | Notes                                   |
|------------|-----------|----------------|-----------------------------------------|
| id         | UUID      | PK             |                                         |
| user_id    | UUID      | FK → USER      |                                         |
| type       | ENUM      | NOT NULL       | Result, Reminder, Marketing             |
| message    | TEXT      | NOT NULL       |                                         |
| is_read    | BOOLEAN   | NOT NULL, DEFAULT FALSE |                                |
| read_at    | TIMESTAMP | NULLABLE       | Populated when candidate reads it       |
| clicked_at | TIMESTAMP | NULLABLE       | For tracking engagement (CTR)           |
| sent_at    | TIMESTAMP | NOT NULL       |                                         |

---

### AUDIT_LOG
Append-only log of all admin and expert actions. Never updated or deleted.

| Field       | Type      | Constraints | Notes                                      |
|-------------|-----------|-------------|--------------------------------------------|
| id          | UUID      | PK          |                                            |
| user_id     | UUID      | FK → USER   | Who performed the action                   |
| action_type | ENUM      | NOT NULL    | Create, Update, Delete                     |
| entity_type | VARCHAR   | NOT NULL    | e.g. "Coupon", "Question", "User"          |
| entity_id   | UUID      | NOT NULL    | The affected record's ID                   |
| old_values  | JSONB     | NULLABLE    | Previous state (for Update/Delete)         |
| new_values  | JSONB     | NULLABLE    | New state (for Create/Update)              |
| ip_address  | VARCHAR   | NULLABLE    |                                            |
| created_at  | TIMESTAMP | NOT NULL    |                                            |

---

### FEEDBACK
Expert commentary on specific questions for quality control.

| Field       | Type      | Constraints   | Notes                      |
|-------------|-----------|---------------|----------------------------|
| id          | UUID      | PK            |                            |
| expert_id   | UUID      | FK → EXPERT   |                            |
| question_id | UUID      | FK → QUESTION |                            |
| comment     | TEXT      | NOT NULL      |                            |
| created_at  | TIMESTAMP | NOT NULL      |                            |

---

## 7. Entity Relationship Overview (ASCII ERD)

```
USER_ROLE ──── USER ──┬── CANDIDATE ──┬── EXAM_ATTEMPT ──┬── ATTEMPT_QUESTION ── CANDIDATE_ANSWER
                      │               │                   │
                      │               └── PAYMENT ───────── COUPON ── COUPON_APPLICABILITY
                      │
                      ├── EXPERT ──┬── TEST_BANK ── TOPIC ──── QUESTION ──┬── QUESTION_ANSWER
                      │           │                                        ├── QUESTION_ATTACHMENT
                      │           └── EXAM ── EXAM_COMPOSITION ────────────└── FEEDBACK
                      │
                      ├── NOTIFICATION
                      └── AUDIT_LOG

EXAM_ATTEMPT ─── EXAM_REPORT ─── REPORT_TOPIC_BREAKDOWN ─── TOPIC
```

**Cardinality Summary:**
```
USER_ROLE        1  ──< N   USER
USER             1  ──< 1   CANDIDATE
USER             1  ──< 1   EXPERT
USER             1  ──< N   NOTIFICATION
USER             1  ──< N   AUDIT_LOG
TEST_BANK        1  ──< N   TOPIC
TOPIC            1  ──< N   QUESTION
QUESTION         1  ──< N   QUESTION_ANSWER
QUESTION         1  ──< N   QUESTION_ATTACHMENT
QUESTION         1  ──< N   FEEDBACK
EXAM             1  ──< N   EXAM_COMPOSITION
EXAM_COMPOSITION N  ──< 1   TOPIC
CANDIDATE        1  ──< N   EXAM_ATTEMPT
EXAM             1  ──< N   EXAM_ATTEMPT
EXAM_ATTEMPT     1  ──< N   ATTEMPT_QUESTION
ATTEMPT_QUESTION 1  ──< 1   CANDIDATE_ANSWER
EXAM_ATTEMPT     1  ──< 1   EXAM_REPORT
EXAM_REPORT      1  ──< N   REPORT_TOPIC_BREAKDOWN
CANDIDATE        1  ──< N   PAYMENT
PAYMENT          N  ──< 1   EXAM
COUPON           1  ──< N   COUPON_APPLICABILITY
PAYMENT          N  ──< 1   COUPON (nullable)
EXPERT           N  >──< N  TEST_BANK (managed by)
EXPERT           1  ──< N   FEEDBACK
```

---

## 8. Detailed Relationship Descriptions

**USER → CANDIDATE / EXPERT:** One USER can be either a CANDIDATE or EXPERT (not both).
This allows a single login system while maintaining separate profile data.

**TEST_BANK → TOPIC → QUESTION:** A test bank contains many topics (e.g. General Nursing,
Pediatrics). Each topic contains a pool of reusable questions. Questions are NEVER tied to
a specific exam — they live in topics and are randomly selected at attempt time.

**EXAM → EXAM_COMPOSITION → TOPIC:** An exam defines how many questions to draw from each
topic. E.g. 20 from General Nursing + 10 from Pediatrics = 30-question exam. The random
selection happens when a candidate starts an attempt.

**EXAM_ATTEMPT → ATTEMPT_QUESTION:** When Sarah starts an exam, the system creates one
EXAM_ATTEMPT record and N ATTEMPT_QUESTION records (one per question selected). The
questions are chosen randomly per EXAM_COMPOSITION rules.

**ATTEMPT_QUESTION → CANDIDATE_ANSWER:** Each question in the attempt can have one
candidate answer. CANDIDATE_ANSWER is separate from QUESTION_ANSWER (the correct answer)
to cleanly separate expert content from candidate submissions.

**EXAM_ATTEMPT → EXAM_REPORT → REPORT_TOPIC_BREAKDOWN:** On completion, a background job
generates one EXAM_REPORT and multiple REPORT_TOPIC_BREAKDOWN rows (one per topic).
This pre-aggregation enables fast analytics without expensive real-time queries.

**COUPON → COUPON_APPLICABILITY:** A coupon can apply to specific exams, entire test banks,
or be site-wide. COUPON_APPLICABILITY is a polymorphic mapping table that makes this
flexible and extensible without schema changes.

**PAYMENT → COUPON:** Payment optionally references a coupon. On payment completion,
the coupon's current_usage_count is atomically incremented and the candidate gains
access to the exam.

---

## 9. Business Rules & Constraints

### Exam Rules
- Questions are randomly selected from TOPIC pool based on EXAM_COMPOSITION
- Same candidate can retake an exam (new EXAM_ATTEMPT created each time)
- Navigation type (Linear/Free) is set per exam by the expert
- Linear: candidate cannot go back to previous questions
- Free: candidate can jump to any question and review answers before submitting
- Candidates can flag any question during the exam for personal review reference

### Attempt Status Flow
```
InProgress → Completed (candidate submits exam)
InProgress → Abandoned (timer expires without submission)
```

### Report Rules
- EXAM_REPORT generated by background job only — never computed on-the-fly
- EXAM_REPORT is immutable — historical scores never change even if question weights change
- REPORT_TOPIC_BREAKDOWN provides per-topic: correct count, incorrect count, score %, time

### Coupon Rules
- Only Admin role can create, view, edit, or delete coupons
- Coupon validated on every payment attempt
- Expired coupons rejected at checkout
- Maxed-out coupons (current_usage_count ≥ max_total_uses) rejected
- Per-candidate limit enforced by counting PAYMENT rows with that coupon and candidate

### User Account Rules
- Only Admin can change account_status
- Disabled/Suspended accounts are rejected at login
- All admin actions on user accounts are logged in AUDIT_LOG

### Data Integrity Rules
- PAYMENT records are immutable (append-only, no updates after completion)
- ATTEMPT_QUESTION records are immutable once the attempt is Completed
- AUDIT_LOG is append-only (no updates, no deletes)
- Questions cannot be hard-deleted if referenced in any ATTEMPT_QUESTION

---

## 10. Redis Session Architecture

Redis acts as the **fast session layer** during an active exam. PostgreSQL (ATTEMPT_QUESTION)
is always the **source of truth**.

### Redis Key Schema
```
exam_session:{attempt_id}     → { currentQuestionIndex, startedAt, status }
exam_timer:{attempt_id}       → { remainingSeconds }  (with TTL = exam duration)
exam_autosave:{attempt_id}    → { answers: { questionId: answerText, flagged: bool } }
```

### Write Flow (per answer)
```
Candidate selects answer
        ↓
1. Save immediately to Redis (exam_autosave:{attempt_id})
        ↓
2. Async write to ATTEMPT_QUESTION + CANDIDATE_ANSWER in PostgreSQL
        ↓
3. Confirm persistence
```

### Resume Flow (on browser refresh or reconnect)
```
Candidate reconnects
        ↓
1. Load EXAM_ATTEMPT from PostgreSQL (get attempt ID)
        ↓
2. Load exam_autosave:{attempt_id} from Redis
        ↓
3. If Redis key exists → resume from Redis state
4. If Redis key expired → resume from PostgreSQL ATTEMPT_QUESTION records
```

### On Attempt Completion
```
Candidate clicks Submit
        ↓
1. Final sync from Redis to PostgreSQL
        ↓
2. Mark EXAM_ATTEMPT status = Completed
        ↓
3. Delete Redis keys for this attempt
        ↓
4. Enqueue background job: GenerateExamReport(attemptId)
```

**Why not Redis alone?**
Redis can fail, keys can expire, and misconfiguration causes data loss.
Exam data is business-critical — PostgreSQL is always the authoritative record.

---

## 11. Background Jobs & Async Processing

| Job                        | Trigger                          | Action                                              |
|----------------------------|----------------------------------|-----------------------------------------------------|
| GenerateExamReport         | EXAM_ATTEMPT marked Completed    | Aggregate ATTEMPT_QUESTION → create EXAM_REPORT + REPORT_TOPIC_BREAKDOWN |
| IncrementCouponUsage       | PAYMENT marked Completed         | Atomically increment COUPON.current_usage_count     |
| SendResultNotification     | EXAM_REPORT generated            | Send notification + email to candidate              |
| AbandonExpiredAttempts     | Scheduled (every 5 min)          | Find InProgress attempts past duration → mark Abandoned |
| DispatchMarketingNotification | Admin trigger                 | Send bulk notifications to candidates               |

---

## 12. Security & Access Control

### Role Permissions Matrix

| Action                          | Admin | Expert | Candidate |
|---------------------------------|-------|--------|-----------|
| Manage USER accounts            | ✅    | ❌     | ❌        |
| Create/Edit TEST_BANK           | ✅    | ✅     | ❌        |
| Create/Edit QUESTION            | ✅    | ✅     | ❌        |
| Create/Edit EXAM                | ✅    | ✅     | ❌        |
| Manage COUPON                   | ✅    | ❌     | ❌        |
| View AUDIT_LOG                  | ✅    | ❌     | ❌        |
| Take EXAM_ATTEMPT               | ❌    | ❌     | ✅        |
| View own EXAM_REPORT            | ❌    | ❌     | ✅        |
| View all EXAM_REPORT            | ✅    | ✅     | ❌        |
| Make PAYMENT                    | ❌    | ❌     | ✅        |

### Authentication & Authorization
- JWT Bearer tokens with role claims
- All endpoints require authorization by default
- Unauthenticated endpoints: POST /auth/login, POST /auth/register only
- Role-based endpoint guards via [Authorize(Roles = "Admin")] attributes
- HyperPay payment verification via server-side webhook only (never frontend)

---

## 13. Scalability & Performance Strategy

### Indexing Strategy
```sql
-- Frequently queried fields
CREATE INDEX idx_candidate_user_id ON candidate(user_id);
CREATE INDEX idx_exam_attempt_candidate ON exam_attempt(candidate_id);
CREATE INDEX idx_exam_attempt_exam ON exam_attempt(exam_id);
CREATE INDEX idx_attempt_question_attempt ON attempt_question(exam_attempt_id);
CREATE INDEX idx_question_topic ON question(topic_id);
CREATE INDEX idx_payment_candidate ON payment(candidate_id);
CREATE INDEX idx_audit_log_user ON audit_log(user_id);
CREATE INDEX idx_audit_log_entity ON audit_log(entity_type, entity_id);
CREATE UNIQUE INDEX idx_coupon_code ON coupon(code);
```

### Partitioning Strategy
- ATTEMPT_QUESTION partitioned by exam_attempt.started_at (monthly partitions)
- AUDIT_LOG partitioned by created_at (monthly partitions)
- Enables efficient data archiving and fast recent-data queries

### Performance Decisions
- EXAM_REPORT pre-generated → avoids expensive real-time aggregation during peak load
- REPORT_TOPIC_BREAKDOWN enables O(1) topic analytics queries
- Redis session layer reduces PostgreSQL write load during active exam windows
- Background jobs decouple heavy processing from HTTP request cycle

---

## 14. Use Case Flow: Sarah Takes an Exam

```
1.  Sarah logs in (POST /auth/login) → receives JWT token
2.  Sarah browses exams (GET /exams?country=Qatar&type=Nursing)
3.  Sarah selects "Qatar NCLEX Simulation Exam"
4.  Sarah purchases exam (POST /payments/initiate)
    → HyperPay checkout → webhook confirms → PAYMENT created → exam unlocked
5.  Sarah starts exam (POST /exams/{examId}/start)
    → System creates EXAM_ATTEMPT (status=InProgress)
    → System runs random selection: 20 from General Nursing + 10 from Pediatrics
    → N ATTEMPT_QUESTION records created
    → Redis session initialized: exam_session:{attemptId}
6.  Sarah sees exam instructions (notes field from EXAM)
7.  Sarah answers Question 1
    → Answer saved to Redis immediately
    → Async write to CANDIDATE_ANSWER + ATTEMPT_QUESTION (PostgreSQL)
8.  Sarah flags Question 3 as confusing
    → ATTEMPT_QUESTION.is_flagged = true (persisted)
9.  If Sarah refreshes browser:
    → System loads from Redis or PostgreSQL fallback → seamless resume
10. Sarah submits exam (POST /exam-attempts/{attemptId}/submit)
    → Redis final sync to PostgreSQL
    → EXAM_ATTEMPT status = Completed
    → Redis keys deleted
    → Background job enqueued: GenerateExamReport(attemptId)
11. Background job runs:
    → Aggregates ATTEMPT_QUESTION by TOPIC
    → Creates EXAM_REPORT + REPORT_TOPIC_BREAKDOWN rows
    → Dispatches result NOTIFICATION to Sarah
12. Sarah views her report (GET /reports/{attemptId})
    → Score, pass/fail status, total time
    → Per-topic breakdown: General Nursing 75%, Pediatrics 60%
    → Flagged questions highlighted for review
    → Personalized recommendations: "Focus on Pediatrics pharmacology"
```

---

## 15. API Layer — Controllers & Endpoints

| Controller           | Endpoints (examples)                                                   | Access     |
|----------------------|------------------------------------------------------------------------|------------|
| AuthController       | POST /auth/login, POST /auth/register                                  | Public     |
| CandidateController  | GET /candidates/me, PUT /candidates/me                                 | Candidate  |
| ExamController       | GET /exams, GET /exams/{id}, POST /exams/{id}/start, POST /attempts/{id}/submit | Mixed |
| QuestionController   | POST /questions, PUT /questions/{id}, DELETE /questions/{id}           | Expert     |
| ExpertController     | GET /experts, GET /experts/{id}                                        | Admin      |
| PaymentController    | POST /payments/initiate, POST /payments/webhook                        | Mixed      |
| ReportController     | GET /reports/{attemptId}                                               | Candidate/Admin |
| CouponController     | POST /coupons, GET /coupons, PUT /coupons/{id}, DELETE /coupons/{id}   | Admin only |
| AdminController      | GET /admin/users, PUT /admin/users/{id}/status, GET /admin/audit-logs  | Admin only |
| NotificationController | GET /notifications, PUT /notifications/{id}/read                    | Candidate  |

---

## 16. Naming Conventions & Development Rules

### Naming Standards
| Element                    | Convention  | Example                          |
|----------------------------|-------------|----------------------------------|
| Classes, Methods, Properties| PascalCase  | ExamService, GetById             |
| Private Fields             | _camelCase  | _dbContext, _examRepo            |
| DTOs                       | Suffix Dto  | ExamResultDto, CreateExamDto     |
| Interfaces                 | Prefix I    | IExamService, IPaymentService    |
| DB Tables                  | snake_case  | exam_attempts, candidate_id      |
| Enums                      | PascalCase  | UserRole.Admin, ExamStatus.Draft |

### Development Order (API-First Rule)
1. Define Domain Entity
2. Create Repository Interface in Domain
3. Define Enums in Domain
4. Create DTO in Application
5. Create Service Interface in Application
6. Implement Service in Application
7. Implement Repository in Infrastructure
8. Create EF Core Configuration
9. Create Controller in API
10. Write xUnit Tests for Service

### Code Quality Rules
- Every class and complex method must have XML documentation comments
- Every new Service class requires xUnit tests for core business logic
- Critical endpoints (Payment, Exam Submission) require integration tests
- No unauthenticated endpoints except /auth/login and /auth/register
- Global Exception Handler returns ProblemDetails (RFC 7807)
- Angular HttpInterceptors handle 401, 403, 500 globally

---

## 17. NuGet Packages Required

### ProExam.API
- Microsoft.AspNetCore.Authentication.JwtBearer
- Swashbuckle.AspNetCore

### ProExam.Application
- FluentValidation.AspNetCore
- AutoMapper
- Hangfire (background jobs)

### ProExam.Infrastructure
- Microsoft.EntityFrameworkCore
- Npgsql.EntityFrameworkCore.PostgreSQL
- Microsoft.EntityFrameworkCore.Tools
- StackExchange.Redis
- BCrypt.Net-Next (password hashing)

---

## 18. AI Agent Ruleset & First Prompt

### AI Agent Rules (include in every session)
```
PROEXAM SIMULATOR — AI AGENT STRICT RULESET v1.0

GOLDEN RULE — APPROVAL PROTOCOL:
1. Before modifying folder structure, changing DB schema, or altering architecture → output
   "Proposed Plan" and WAIT for approval.
2. If a task requires changing more than 20 lines of core logic → propose first, wait for approval.
3. If any requirement is unclear from the PRD → STOP and ask. Never guess business logic.
4. Never delete any file without explicit approval.
5. Complete and confirm ONE task before moving to the next.
6. Commit after every approved change with a clear commit message.

CODE STYLE:
- Backend (.NET 8): PascalCase for classes/methods, _camelCase for private fields
- Architecture: Controller → Service → Repository (never skip layers)
- Frontend (Angular): camelCase variables, feature-first folder structure, RxJS for state
- Database (PostgreSQL): snake_case table names and column names

SECURITY:
- All endpoints require JWT authorization except /auth/login and /auth/register
- Payment verification via server-side HyperPay webhook ONLY
- Never implement payment logic on the frontend

DEVELOPMENT ORDER (API-FIRST):
Domain Entity → Repository Interface → DTO → Service Interface →
Service Implementation → Repository Implementation → Controller → Tests

PHASE LOCK:
Only work on the current PRD phase. Do not advance to next phase
without explicit approval from Karam Khalid.
```

### First Prompt for AI Agent (Project Skeleton)
```
I am building ProExam Simulator — a nursing exam prep SaaS for Qatar and UAE.
Tech Stack: .NET 8 Web API, PostgreSQL, Entity Framework Core, Redis, Clean Architecture.

Adhere strictly to the ProExam Simulator AI Agent Ruleset at all times.

Your ONLY task right now is to scaffold the ProExam.Domain project layer:
- Create the project file (ProExam.Domain.csproj)
- Create all 21 entity classes under /Entities/ with correct namespace and properties
- Create all 10 enums under /Enums/
- Create all repository interfaces under /Interfaces/Repositories/
- Create service interfaces under /Interfaces/Services/

Rules:
1. Empty placeholder classes with correct namespace and property signatures ONLY
2. No business logic, no EF Core attributes, no external dependencies
3. Every class must include XML documentation comments
4. After scaffolding, list every file created
5. WAIT for my approval before touching any other layer

Start now. Output Domain layer only.
```
