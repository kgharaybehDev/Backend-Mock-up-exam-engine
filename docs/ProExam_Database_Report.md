# ProExam Simulator — Full Database Design Report

**Version:** 2.0  
**Author:** Karam Khalid  
**Status:** Approved for Development  
**Database:** PostgreSQL 15+  
**ORM:** Entity Framework Core (.NET 8)  

---

## Table of Contents

1. [Database Overview](#1-database-overview)
2. [Enumerations (ENUM Types)](#2-enumerations-enum-types)
3. [Table Definitions (22 Tables)](#3-table-definitions-22-tables)
4. [Relationships & Foreign Keys](#4-relationships--foreign-keys)
5. [Indexing Strategy](#5-indexing-strategy)
6. [Partitioning Strategy](#6-partitioning-strategy)
7. [Data Integrity Rules](#7-data-integrity-rules)
8. [Redis Session Schema (Non-relational)](#8-redis-session-schema-non-relational)
9. [Database Design Decisions](#9-database-design-decisions)
10. [Entity Relationship Summary](#10-entity-relationship-summary)

---

## 1. Database Overview

ProExam Simulator uses **PostgreSQL 15+** as its primary relational database, accessed via
**Entity Framework Core** with the Npgsql provider. The schema is organized around five
functional domains:

| Domain              | Tables                                                                 | Purpose                              |
|---------------------|------------------------------------------------------------------------|--------------------------------------|
| User & Identity     | user, user_role, candidate, expert                                     | Authentication, profiles, permissions |
| Content / Test Bank | test_bank, topic, question, question_answer, question_attachment       | Question pool management             |
| Exam & Attempt      | exam, exam_composition, exam_attempt, attempt_question, candidate_answer | Exam delivery and session tracking  |
| Report & Analytics  | exam_report, report_topic_breakdown                                    | Diagnostic results                   |
| Financial & Support | coupon, coupon_applicability, payment, notification, audit_log, feedback | Payments, admin, compliance         |

**Total Tables:** 22  
**Total Entities:** 22  
**Naming Convention:** All table and column names use `snake_case` (PostgreSQL standard)  
**Primary Keys:** All tables use `UUID` primary keys (generated server-side)  
**Timestamps:** All timestamps use `TIMESTAMPTZ` (timezone-aware)  

---

## 2. Enumerations (ENUM Types)

All enumerations are defined as PostgreSQL ENUM types for type safety and query performance.

```sql
-- User & Account
CREATE TYPE user_role_enum       AS ENUM ('Admin', 'Expert', 'Candidate');
CREATE TYPE account_status_enum  AS ENUM ('Active', 'Disabled', 'Suspended');

-- Exam
CREATE TYPE exam_status_enum     AS ENUM ('Draft', 'Published', 'Archived');
CREATE TYPE navigation_type_enum AS ENUM ('Linear', 'Free');
CREATE TYPE attempt_status_enum  AS ENUM ('InProgress', 'Completed', 'Abandoned');

-- Financial
CREATE TYPE payment_status_enum  AS ENUM ('Pending', 'Completed', 'Failed');
CREATE TYPE discount_type_enum   AS ENUM ('Percentage', 'FixedAmount');
CREATE TYPE coupon_target_enum   AS ENUM ('Exam', 'TestBank', 'SiteWide');

-- Content
CREATE TYPE attachment_type_enum AS ENUM ('Image', 'PDF', 'Video');
CREATE TYPE notification_type_enum AS ENUM ('Result', 'Reminder', 'Marketing');
CREATE TYPE audit_action_enum    AS ENUM ('Create', 'Update', 'Delete');
```

---

## 3. Table Definitions (22 Tables)

---

### 3.1 `user_role`
Defines system permission levels. Seeded at startup.

```sql
CREATE TABLE user_role (
    id          SERIAL       PRIMARY KEY,
    name        VARCHAR(50)  NOT NULL UNIQUE,
    description VARCHAR(255)
);
```

| Column      | Type         | Constraints  | Notes                              |
|-------------|--------------|--------------|-------------------------------------|
| id          | SERIAL (INT) | PK           | Seeded: 1=Admin, 2=Expert, 3=Candidate |
| name        | VARCHAR(50)  | NOT NULL, UQ | Admin, Expert, Candidate           |
| description | VARCHAR(255) | NULLABLE     |                                    |

**Seed Data:**
```sql
INSERT INTO user_role (id, name, description) VALUES
  (1, 'Admin',     'Full system access including user management and coupons'),
  (2, 'Expert',    'Can create and manage questions and exams'),
  (3, 'Candidate', 'Can purchase and take exams, view own reports');
```

---

### 3.2 `user`
Base identity record for all system users.

```sql
CREATE TABLE "user" (
    id             UUID         PRIMARY KEY DEFAULT gen_random_uuid(),
    email          VARCHAR(255) NOT NULL UNIQUE,
    password_hash  VARCHAR(255) NOT NULL,
    first_name     VARCHAR(100) NOT NULL,
    last_name      VARCHAR(100) NOT NULL,
    account_status account_status_enum NOT NULL DEFAULT 'Active',
    role_id        INT          NOT NULL REFERENCES user_role(id),
    last_login     TIMESTAMPTZ,
    last_logout    TIMESTAMPTZ,
    created_at     TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);
```

| Column         | Type               | Constraints            | Notes                          |
|----------------|--------------------|------------------------|--------------------------------|
| id             | UUID               | PK                     | Auto-generated                 |
| email          | VARCHAR(255)       | NOT NULL, UNIQUE       | Login identifier               |
| password_hash  | VARCHAR(255)       | NOT NULL               | BCrypt hashed, never plaintext |
| first_name     | VARCHAR(100)       | NOT NULL               |                                |
| last_name      | VARCHAR(100)       | NOT NULL               |                                |
| account_status | account_status_enum| NOT NULL, DEFAULT Active| Only Admin can modify          |
| role_id        | INT                | NOT NULL, FK           | References user_role           |
| last_login     | TIMESTAMPTZ        | NULLABLE               | Updated on each successful login |
| last_logout    | TIMESTAMPTZ        | NULLABLE               | Updated on logout              |
| created_at     | TIMESTAMPTZ        | NOT NULL               | Auto-set on insert             |

**Business Rules:**
- `account_status` can only be changed by users with role = Admin
- Disabled or Suspended users are rejected at authentication
- Email is case-insensitively unique (store lowercase)
- password_hash uses BCrypt with cost factor ≥ 12

---

### 3.3 `candidate`
Extends `user` for exam-taking profiles.

```sql
CREATE TABLE candidate (
    id                   UUID         PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id              UUID         NOT NULL UNIQUE REFERENCES "user"(id) ON DELETE CASCADE,
    specialization       VARCHAR(100),
    certification_target VARCHAR(150),
    country              VARCHAR(100) NOT NULL,
    created_at           TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);
```

| Column               | Type         | Constraints      | Notes                          |
|----------------------|--------------|------------------|--------------------------------|
| id                   | UUID         | PK               |                                |
| user_id              | UUID         | NOT NULL, UNIQUE, FK | One-to-one with user       |
| specialization       | VARCHAR(100) | NULLABLE         | e.g. Nursing, Engineering      |
| certification_target | VARCHAR(150) | NULLABLE         | Target certification name      |
| country              | VARCHAR(100) | NOT NULL         | Qatar, UAE, Jordan, etc.       |
| created_at           | TIMESTAMPTZ  | NOT NULL         |                                |

---

### 3.4 `expert`
Extends `user` for question/exam creators.

```sql
CREATE TABLE expert (
    id              UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id         UUID        NOT NULL UNIQUE REFERENCES "user"(id) ON DELETE CASCADE,
    expertise_areas TEXT,
    qualifications  TEXT,
    is_verified     BOOLEAN     NOT NULL DEFAULT FALSE,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
```

| Column          | Type        | Constraints      | Notes                              |
|-----------------|-------------|------------------|------------------------------------|
| id              | UUID        | PK               |                                    |
| user_id         | UUID        | NOT NULL, UNIQUE, FK | One-to-one with user           |
| expertise_areas | TEXT        | NULLABLE         | JSON array or comma-separated list |
| qualifications  | TEXT        | NULLABLE         | Professional credentials           |
| is_verified     | BOOLEAN     | NOT NULL, DEFAULT FALSE | Admin must verify before publishing |
| created_at      | TIMESTAMPTZ | NOT NULL         |                                    |

---

### 3.5 `test_bank`
A curated pool of questions for a specific country and certification type.

```sql
CREATE TABLE test_bank (
    id                 UUID         PRIMARY KEY DEFAULT gen_random_uuid(),
    name               VARCHAR(200) NOT NULL,
    country            VARCHAR(100) NOT NULL,
    certification_type VARCHAR(100) NOT NULL,
    description        TEXT,
    created_by         UUID         REFERENCES expert(id),
    created_at         TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);
```

| Column             | Type         | Constraints | Notes                             |
|--------------------|--------------|-------------|-----------------------------------|
| id                 | UUID         | PK          |                                   |
| name               | VARCHAR(200) | NOT NULL    | e.g. "Qatar NCLEX Nursing Bank"   |
| country            | VARCHAR(100) | NOT NULL    | Qatar, UAE, USA, Jordan, etc.     |
| certification_type | VARCHAR(100) | NOT NULL    | Nursing, Engineering, CPA, etc.   |
| description        | TEXT         | NULLABLE    |                                   |
| created_by         | UUID         | FK, NULLABLE| References expert(id)             |
| created_at         | TIMESTAMPTZ  | NOT NULL    |                                   |

---

### 3.6 `topic`
A subject area within a test bank; contains the question pool.

```sql
CREATE TABLE topic (
    id              UUID         PRIMARY KEY DEFAULT gen_random_uuid(),
    test_bank_id    UUID         NOT NULL REFERENCES test_bank(id) ON DELETE CASCADE,
    name            VARCHAR(150) NOT NULL,
    description     TEXT,
    total_questions INT          NOT NULL DEFAULT 0
);
```

| Column          | Type         | Constraints       | Notes                                |
|-----------------|--------------|-------------------|--------------------------------------|
| id              | UUID         | PK                |                                      |
| test_bank_id    | UUID         | NOT NULL, FK      | References test_bank(id)             |
| name            | VARCHAR(150) | NOT NULL          | e.g. "General Nursing", "Pediatrics" |
| description     | TEXT         | NULLABLE          |                                      |
| total_questions | INT          | NOT NULL, DEFAULT 0 | Cached count; updated on question insert/delete |

**Note:** `total_questions` is a denormalized cached count. Updated via application logic
(not a trigger) whenever questions are inserted or soft-deleted.

---

### 3.7 `question`
A single question belonging to a topic. Reusable across multiple exams.

```sql
CREATE TABLE question (
    id              UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    topic_id        UUID        NOT NULL REFERENCES topic(id),
    expert_id       UUID        NOT NULL REFERENCES expert(id),
    body            TEXT        NOT NULL,
    difficulty_level INT        NOT NULL CHECK (difficulty_level BETWEEN 1 AND 3),
    is_active       BOOLEAN     NOT NULL DEFAULT TRUE,
    created_at      TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
```

| Column           | Type        | Constraints                          | Notes                          |
|------------------|-------------|--------------------------------------|--------------------------------|
| id               | UUID        | PK                                   |                                |
| topic_id         | UUID        | NOT NULL, FK                         | References topic(id)           |
| expert_id        | UUID        | NOT NULL, FK                         | Question author                |
| body             | TEXT        | NOT NULL                             | HTML supported for rich content|
| difficulty_level | INT         | NOT NULL, CHECK (1–3)                | 1=Easy, 2=Medium, 3=Hard       |
| is_active        | BOOLEAN     | NOT NULL, DEFAULT TRUE               | Soft-delete flag               |
| created_at       | TIMESTAMPTZ | NOT NULL                             |                                |

**Business Rules:**
- Questions are NEVER hard-deleted if referenced in any `attempt_question`
- Use `is_active = FALSE` to retire a question (soft-delete)
- Questions are reusable: same question can appear in multiple exams

---

### 3.8 `question_answer`
The correct answer and explanation for a question, authored by an expert.

```sql
CREATE TABLE question_answer (
    id             UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    question_id    UUID NOT NULL UNIQUE REFERENCES question(id) ON DELETE CASCADE,
    expert_id      UUID NOT NULL REFERENCES expert(id),
    correct_answer TEXT NOT NULL,
    explanation    TEXT
);
```

| Column         | Type | Constraints              | Notes                                |
|----------------|------|--------------------------|--------------------------------------|
| id             | UUID | PK                       |                                      |
| question_id    | UUID | NOT NULL, UNIQUE, FK     | One-to-one: each question has one correct answer |
| expert_id      | UUID | NOT NULL, FK             | Who authored this answer             |
| correct_answer | TEXT | NOT NULL                 | The correct answer text              |
| explanation    | TEXT | NULLABLE                 | Shown to candidate after exam        |

---

### 3.9 `question_attachment`
Optional file attachments linked to a question (images, PDFs, videos).

```sql
CREATE TABLE question_attachment (
    id            UUID                PRIMARY KEY DEFAULT gen_random_uuid(),
    question_id   UUID                NOT NULL REFERENCES question(id) ON DELETE CASCADE,
    file_path_url VARCHAR(500)        NOT NULL,
    file_type     attachment_type_enum NOT NULL,
    display_order INT                 NOT NULL DEFAULT 1,
    alt_text      VARCHAR(500),
    language_code VARCHAR(10)         DEFAULT 'en'
);
```

| Column        | Type                 | Constraints  | Notes                                |
|---------------|----------------------|--------------|--------------------------------------|
| id            | UUID                 | PK           |                                      |
| question_id   | UUID                 | NOT NULL, FK | References question(id)              |
| file_path_url | VARCHAR(500)         | NOT NULL     | Cloud storage URL (S3, Azure Blob)   |
| file_type     | attachment_type_enum | NOT NULL     | Image, PDF, Video                    |
| display_order | INT                  | NOT NULL     | Rendering order (1, 2, 3…)           |
| alt_text      | VARCHAR(500)         | NULLABLE     | Accessibility description            |
| language_code | VARCHAR(10)          | DEFAULT 'en' | en, ar, fr etc. for multilingual content |

---

### 3.10 `candidate_answer`
What a candidate actually submitted for a question during an attempt.

```sql
CREATE TABLE candidate_answer (
    id                   UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    attempt_question_id  UUID        NOT NULL UNIQUE REFERENCES attempt_question(id),
    answer_text          TEXT,
    is_correct           BOOLEAN     NOT NULL DEFAULT FALSE,
    submitted_at         TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
```

| Column              | Type        | Constraints        | Notes                              |
|---------------------|-------------|--------------------|------------------------------------|
| id                  | UUID        | PK                 |                                    |
| attempt_question_id | UUID        | NOT NULL, UNIQUE, FK | One-to-one with attempt_question |
| answer_text         | TEXT        | NULLABLE           | NULL if candidate skipped question |
| is_correct          | BOOLEAN     | NOT NULL           | Computed on submission             |
| submitted_at        | TIMESTAMPTZ | NOT NULL           |                                    |

---

### 3.11 `exam`
A published exam that candidates can purchase and take.

```sql
CREATE TABLE exam (
    id               UUID                 PRIMARY KEY DEFAULT gen_random_uuid(),
    test_bank_id     UUID                 NOT NULL REFERENCES test_bank(id),
    expert_id        UUID                 NOT NULL REFERENCES expert(id),
    title            VARCHAR(250)         NOT NULL,
    description      TEXT,
    notes            TEXT,
    duration_minutes INT                  NOT NULL CHECK (duration_minutes > 0),
    pass_score       INT                  NOT NULL CHECK (pass_score BETWEEN 1 AND 100),
    navigation_type  navigation_type_enum NOT NULL DEFAULT 'Free',
    status           exam_status_enum     NOT NULL DEFAULT 'Draft',
    price            DECIMAL(10, 2)       NOT NULL CHECK (price >= 0),
    created_at       TIMESTAMPTZ          NOT NULL DEFAULT NOW()
);
```

| Column           | Type                 | Constraints                   | Notes                                |
|------------------|----------------------|-------------------------------|--------------------------------------|
| id               | UUID                 | PK                            |                                      |
| test_bank_id     | UUID                 | NOT NULL, FK                  | References test_bank(id)             |
| expert_id        | UUID                 | NOT NULL, FK                  | Exam creator                         |
| title            | VARCHAR(250)         | NOT NULL                      |                                      |
| description      | TEXT                 | NULLABLE                      |                                      |
| notes            | TEXT                 | NULLABLE                      | Instructions shown before exam starts|
| duration_minutes | INT                  | NOT NULL, CHECK > 0           | Total time limit                     |
| pass_score       | INT                  | NOT NULL, CHECK 1–100         | Minimum % to pass                    |
| navigation_type  | navigation_type_enum | NOT NULL, DEFAULT 'Free'      | Linear = no going back; Free = jump anywhere |
| status           | exam_status_enum     | NOT NULL, DEFAULT 'Draft'     | Only Published exams are purchasable |
| price            | DECIMAL(10,2)        | NOT NULL, CHECK >= 0          | In local currency                    |
| created_at       | TIMESTAMPTZ          | NOT NULL                      |                                      |

---

### 3.12 `exam_composition`
Rules for random question selection per topic for a specific exam.

```sql
CREATE TABLE exam_composition (
    id             UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    exam_id        UUID NOT NULL REFERENCES exam(id) ON DELETE CASCADE,
    topic_id       UUID NOT NULL REFERENCES topic(id),
    question_count INT  NOT NULL CHECK (question_count > 0),
    UNIQUE (exam_id, topic_id)
);
```

| Column         | Type | Constraints            | Notes                                        |
|----------------|------|------------------------|----------------------------------------------|
| id             | UUID | PK                     |                                              |
| exam_id        | UUID | NOT NULL, FK           | References exam(id)                          |
| topic_id       | UUID | NOT NULL, FK           | References topic(id)                         |
| question_count | INT  | NOT NULL, CHECK > 0    | # of random questions to draw from this topic|
| —              | —    | UNIQUE(exam_id,topic_id)| One rule per topic per exam                 |

**Business Rule:** Sum of all `question_count` values for a given `exam_id` = total exam questions.

---

### 3.13 `exam_attempt`
One candidate's single sitting of a specific exam.

```sql
CREATE TABLE exam_attempt (
    id                 UUID                 PRIMARY KEY DEFAULT gen_random_uuid(),
    candidate_id       UUID                 NOT NULL REFERENCES candidate(id),
    exam_id            UUID                 NOT NULL REFERENCES exam(id),
    score              INT                  CHECK (score BETWEEN 0 AND 100),
    passed             BOOLEAN,
    total_time_seconds INT                  CHECK (total_time_seconds >= 0),
    status             attempt_status_enum  NOT NULL DEFAULT 'InProgress',
    started_at         TIMESTAMPTZ          NOT NULL DEFAULT NOW(),
    completed_at       TIMESTAMPTZ
);
```

| Column             | Type                | Constraints          | Notes                                |
|--------------------|---------------------|----------------------|--------------------------------------|
| id                 | UUID                | PK                   |                                      |
| candidate_id       | UUID                | NOT NULL, FK         | References candidate(id)             |
| exam_id            | UUID                | NOT NULL, FK         | References exam(id)                  |
| score              | INT                 | NULLABLE, CHECK 0–100| Populated on completion              |
| passed             | BOOLEAN             | NULLABLE             | Populated on completion              |
| total_time_seconds | INT                 | NULLABLE, CHECK >= 0 | Populated on completion              |
| status             | attempt_status_enum | NOT NULL             | InProgress → Completed or Abandoned  |
| started_at         | TIMESTAMPTZ         | NOT NULL             |                                      |
| completed_at       | TIMESTAMPTZ         | NULLABLE             | NULL until submitted                 |

**Status Flow:** `InProgress` → `Completed` (candidate submits) or `Abandoned` (timer expires)

---

### 3.14 `attempt_question`
One question within a candidate's exam attempt. **Immutable once attempt is Completed.**

```sql
CREATE TABLE attempt_question (
    id                  UUID    PRIMARY KEY DEFAULT gen_random_uuid(),
    exam_attempt_id     UUID    NOT NULL REFERENCES exam_attempt(id) ON DELETE CASCADE,
    question_id         UUID    NOT NULL REFERENCES question(id),
    candidate_answer_id UUID    REFERENCES candidate_answer(id),
    order_index         INT     NOT NULL,
    time_spent_seconds  INT     NOT NULL DEFAULT 0 CHECK (time_spent_seconds >= 0),
    is_correct          BOOLEAN,
    is_flagged          BOOLEAN NOT NULL DEFAULT FALSE,
    UNIQUE (exam_attempt_id, order_index)
);
```

| Column              | Type    | Constraints                    | Notes                              |
|---------------------|---------|--------------------------------|------------------------------------|
| id                  | UUID    | PK                             |                                    |
| exam_attempt_id     | UUID    | NOT NULL, FK                   | References exam_attempt(id)        |
| question_id         | UUID    | NOT NULL, FK                   | References question(id)            |
| candidate_answer_id | UUID    | FK, NULLABLE                   | NULL if unanswered                 |
| order_index         | INT     | NOT NULL, UNIQUE per attempt   | Position in exam (1, 2, 3…)        |
| time_spent_seconds  | INT     | NOT NULL, DEFAULT 0, CHECK >= 0| Time candidate spent on question   |
| is_correct          | BOOLEAN | NULLABLE                       | Populated on submission            |
| is_flagged          | BOOLEAN | NOT NULL, DEFAULT FALSE        | Candidate flagged for review       |

**Source of Truth:** This table is the authoritative record of what a candidate answered.
Redis is only a fast session cache; on completion, all data is synced here.

---

### 3.15 `exam_report`
Pre-generated immutable report produced by background job after attempt completion.

```sql
CREATE TABLE exam_report (
    id               UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    exam_attempt_id  UUID        NOT NULL UNIQUE REFERENCES exam_attempt(id),
    candidate_id     UUID        NOT NULL REFERENCES candidate(id),
    flagged_questions JSONB,
    recommendations  JSONB,
    generated_at     TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
```

| Column            | Type        | Constraints        | Notes                                  |
|-------------------|-------------|--------------------|-----------------------------------------|
| id                | UUID        | PK                 |                                         |
| exam_attempt_id   | UUID        | NOT NULL, UNIQUE, FK | One-to-one: one report per attempt   |
| candidate_id      | UUID        | NOT NULL, FK       |                                         |
| flagged_questions | JSONB       | NULLABLE           | Array of flagged question IDs + bodies  |
| recommendations   | JSONB       | NULLABLE           | Rule-based or AI-generated study advice |
| generated_at      | TIMESTAMPTZ | NOT NULL           |                                         |

**Business Rules:**
- NEVER recomputed after initial generation — historical record is immutable
- Generated by background job; HTTP response returns "report pending" until ready
- If question weights change in future, past reports are unaffected

---

### 3.16 `report_topic_breakdown`
Per-topic analytics for a report. Enables fast O(1) topic queries without aggregation.

```sql
CREATE TABLE report_topic_breakdown (
    id                  UUID           PRIMARY KEY DEFAULT gen_random_uuid(),
    report_id           UUID           NOT NULL REFERENCES exam_report(id) ON DELETE CASCADE,
    topic_id            UUID           NOT NULL REFERENCES topic(id),
    correct_count       INT            NOT NULL DEFAULT 0,
    incorrect_count     INT            NOT NULL DEFAULT 0,
    score_percent       DECIMAL(5, 2)  NOT NULL,
    time_spent_seconds  INT            NOT NULL DEFAULT 0,
    UNIQUE (report_id, topic_id)
);
```

| Column             | Type          | Constraints              | Notes                             |
|--------------------|---------------|--------------------------|-----------------------------------|
| id                 | UUID          | PK                       |                                   |
| report_id          | UUID          | NOT NULL, FK             | References exam_report(id)        |
| topic_id           | UUID          | NOT NULL, FK             | References topic(id)              |
| correct_count      | INT           | NOT NULL, DEFAULT 0      |                                   |
| incorrect_count    | INT           | NOT NULL, DEFAULT 0      |                                   |
| score_percent      | DECIMAL(5,2)  | NOT NULL                 | correct / total × 100             |
| time_spent_seconds | INT           | NOT NULL, DEFAULT 0      | Total time spent on this topic    |
| —                  | —             | UNIQUE(report_id,topic_id)| One breakdown row per topic per report |

---

### 3.17 `coupon`
Discount codes managed exclusively by Admin users.

```sql
CREATE TABLE coupon (
    id                      UUID               PRIMARY KEY DEFAULT gen_random_uuid(),
    created_by              UUID               NOT NULL REFERENCES "user"(id),
    code                    VARCHAR(10)        NOT NULL UNIQUE,
    description             VARCHAR(500),
    discount_type           discount_type_enum NOT NULL,
    discount_value          DECIMAL(10, 2)     NOT NULL CHECK (discount_value > 0),
    max_total_uses          INT                NOT NULL CHECK (max_total_uses > 0),
    max_uses_per_candidate  INT                NOT NULL DEFAULT 1 CHECK (max_uses_per_candidate > 0),
    current_usage_count     INT                NOT NULL DEFAULT 0,
    expires_at              TIMESTAMPTZ        NOT NULL,
    created_at              TIMESTAMPTZ        NOT NULL DEFAULT NOW()
);
```

| Column                 | Type               | Constraints               | Notes                              |
|------------------------|--------------------|---------------------------|------------------------------------|
| id                     | UUID               | PK                        |                                    |
| created_by             | UUID               | NOT NULL, FK              | Must be Admin-role user            |
| code                   | VARCHAR(10)        | NOT NULL, UNIQUE          | 6–8 alphanumeric chars             |
| description            | VARCHAR(500)       | NULLABLE                  | Internal admin note                |
| discount_type          | discount_type_enum | NOT NULL                  | Percentage or FixedAmount          |
| discount_value         | DECIMAL(10,2)      | NOT NULL, CHECK > 0       | % value or fixed currency amount   |
| max_total_uses         | INT                | NOT NULL, CHECK > 0       | System-wide cap                    |
| max_uses_per_candidate | INT                | NOT NULL, DEFAULT 1       | Per-user cap                       |
| current_usage_count    | INT                | NOT NULL, DEFAULT 0       | Incremented atomically on payment  |
| expires_at             | TIMESTAMPTZ        | NOT NULL                  |                                    |
| created_at             | TIMESTAMPTZ        | NOT NULL                  |                                    |

**Business Rules:**
- Only Admin role can INSERT, UPDATE, DELETE coupons
- Validated on every payment attempt (not cached)
- `current_usage_count` incremented atomically via `UPDATE ... WHERE id = ? AND current_usage_count < max_total_uses`
- Expired or maxed coupons rejected at checkout with appropriate error

---

### 3.18 `coupon_applicability`
Polymorphic mapping of what a coupon applies to. Extensible without schema changes.

```sql
CREATE TABLE coupon_applicability (
    id          UUID               PRIMARY KEY DEFAULT gen_random_uuid(),
    coupon_id   UUID               NOT NULL REFERENCES coupon(id) ON DELETE CASCADE,
    target_type coupon_target_enum NOT NULL,
    target_id   UUID
);
```

| Column      | Type               | Constraints | Notes                                          |
|-------------|--------------------|-------------|------------------------------------------------|
| id          | UUID               | PK          |                                                |
| coupon_id   | UUID               | NOT NULL, FK| References coupon(id)                          |
| target_type | coupon_target_enum | NOT NULL    | Exam, TestBank, SiteWide                       |
| target_id   | UUID               | NULLABLE    | NULL when SiteWide; FK to exam or test_bank id |

**Extensibility:** Future `target_type` values (Country, Category, Specialty, Organization)
can be added to the ENUM without changing the table structure.

---

### 3.19 `payment`
Financial transaction record. Immutable once Completed.

```sql
CREATE TABLE payment (
    id               UUID                 PRIMARY KEY DEFAULT gen_random_uuid(),
    candidate_id     UUID                 NOT NULL REFERENCES candidate(id),
    exam_id          UUID                 NOT NULL REFERENCES exam(id),
    coupon_id        UUID                 REFERENCES coupon(id),
    amount           DECIMAL(10, 2)       NOT NULL CHECK (amount >= 0),
    discount_applied DECIMAL(10, 2)       NOT NULL DEFAULT 0,
    currency         VARCHAR(10)          NOT NULL DEFAULT 'QAR',
    status           payment_status_enum  NOT NULL DEFAULT 'Pending',
    hyperpay_id      VARCHAR(255),
    paid_at          TIMESTAMPTZ
);
```

| Column           | Type                | Constraints      | Notes                              |
|------------------|---------------------|------------------|------------------------------------|
| id               | UUID                | PK               |                                    |
| candidate_id     | UUID                | NOT NULL, FK     | References candidate(id)           |
| exam_id          | UUID                | NOT NULL, FK     | References exam(id)                |
| coupon_id        | UUID                | FK, NULLABLE     | NULL if no coupon applied          |
| amount           | DECIMAL(10,2)       | NOT NULL, CHECK >= 0 | Final charged amount           |
| discount_applied | DECIMAL(10,2)       | NOT NULL, DEFAULT 0  | Coupon discount amount         |
| currency         | VARCHAR(10)         | NOT NULL         | QAR, AED, USD, JOD, etc.          |
| status           | payment_status_enum | NOT NULL         | Pending → Completed or Failed      |
| hyperpay_id      | VARCHAR(255)        | NULLABLE         | HyperPay transaction reference ID  |
| paid_at          | TIMESTAMPTZ         | NULLABLE         | Populated on Completed status      |

**Business Rules:**
- Payment verification via HyperPay server-side webhook ONLY
- Never perform payment verification on the frontend
- Completed payment grants candidate access to the exam
- Records are immutable once status = Completed

---

### 3.20 `notification`
System messages sent to users.

```sql
CREATE TABLE notification (
    id         UUID                    PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id    UUID                    NOT NULL REFERENCES "user"(id) ON DELETE CASCADE,
    type       notification_type_enum  NOT NULL,
    message    TEXT                    NOT NULL,
    is_read    BOOLEAN                 NOT NULL DEFAULT FALSE,
    read_at    TIMESTAMPTZ,
    clicked_at TIMESTAMPTZ,
    sent_at    TIMESTAMPTZ             NOT NULL DEFAULT NOW()
);
```

| Column     | Type                   | Constraints | Notes                           |
|------------|------------------------|-------------|---------------------------------|
| id         | UUID                   | PK          |                                 |
| user_id    | UUID                   | NOT NULL, FK| References user(id)             |
| type       | notification_type_enum | NOT NULL    | Result, Reminder, Marketing     |
| message    | TEXT                   | NOT NULL    |                                 |
| is_read    | BOOLEAN                | NOT NULL    | Updated when candidate views it |
| read_at    | TIMESTAMPTZ            | NULLABLE    | Timestamp of first read         |
| clicked_at | TIMESTAMPTZ            | NULLABLE    | For CTR tracking                |
| sent_at    | TIMESTAMPTZ            | NOT NULL    |                                 |

---

### 3.21 `audit_log`
Append-only compliance log of all Admin and Expert actions. Never updated or deleted.

```sql
CREATE TABLE audit_log (
    id          UUID                PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id     UUID                NOT NULL REFERENCES "user"(id),
    action_type audit_action_enum   NOT NULL,
    entity_type VARCHAR(100)        NOT NULL,
    entity_id   UUID                NOT NULL,
    old_values  JSONB,
    new_values  JSONB,
    ip_address  VARCHAR(50),
    created_at  TIMESTAMPTZ         NOT NULL DEFAULT NOW()
);
```

| Column      | Type             | Constraints | Notes                                  |
|-------------|------------------|-------------|----------------------------------------|
| id          | UUID             | PK          |                                        |
| user_id     | UUID             | NOT NULL, FK| Who performed the action               |
| action_type | audit_action_enum| NOT NULL    | Create, Update, Delete                 |
| entity_type | VARCHAR(100)     | NOT NULL    | e.g. "coupon", "question", "user"      |
| entity_id   | UUID             | NOT NULL    | The affected record's PK               |
| old_values  | JSONB            | NULLABLE    | Previous state (for Update/Delete)     |
| new_values  | JSONB            | NULLABLE    | New state (for Create/Update)          |
| ip_address  | VARCHAR(50)      | NULLABLE    | Request origin                         |
| created_at  | TIMESTAMPTZ      | NOT NULL    | Auto-set on insert                     |

**Rules:** Append-only — no UPDATE or DELETE operations ever permitted on this table.

---

### 3.22 `feedback`
Expert commentary on specific questions for quality control.

```sql
CREATE TABLE feedback (
    id          UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    expert_id   UUID        NOT NULL REFERENCES expert(id),
    question_id UUID        NOT NULL REFERENCES question(id),
    comment     TEXT        NOT NULL,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
```

| Column      | Type        | Constraints | Notes                    |
|-------------|-------------|-------------|--------------------------|
| id          | UUID        | PK          |                          |
| expert_id   | UUID        | NOT NULL, FK| Expert who left feedback |
| question_id | UUID        | NOT NULL, FK| Question being reviewed  |
| comment     | TEXT        | NOT NULL    |                          |
| created_at  | TIMESTAMPTZ | NOT NULL    |                          |

---

## 4. Relationships & Foreign Keys

| Relationship                                 | Type       | Cardinality | On Delete      |
|----------------------------------------------|------------|-------------|----------------|
| user_role → user                             | 1-to-many  | 1:N         | RESTRICT       |
| user → candidate                             | 1-to-1     | 1:1         | CASCADE        |
| user → expert                                | 1-to-1     | 1:1         | CASCADE        |
| user → notification                          | 1-to-many  | 1:N         | CASCADE        |
| user → audit_log                             | 1-to-many  | 1:N         | RESTRICT       |
| test_bank → topic                            | 1-to-many  | 1:N         | CASCADE        |
| test_bank → exam                             | 1-to-many  | 1:N         | RESTRICT       |
| topic → question                             | 1-to-many  | 1:N         | RESTRICT       |
| topic → exam_composition                     | 1-to-many  | 1:N         | RESTRICT       |
| topic → report_topic_breakdown               | 1-to-many  | 1:N         | RESTRICT       |
| question → question_answer                   | 1-to-1     | 1:1         | CASCADE        |
| question → question_attachment               | 1-to-many  | 1:N         | CASCADE        |
| question → attempt_question                  | 1-to-many  | 1:N         | RESTRICT       |
| question → feedback                          | 1-to-many  | 1:N         | CASCADE        |
| expert → question                            | 1-to-many  | 1:N         | RESTRICT       |
| expert → feedback                            | 1-to-many  | 1:N         | RESTRICT       |
| exam → exam_composition                      | 1-to-many  | 1:N         | CASCADE        |
| exam → exam_attempt                          | 1-to-many  | 1:N         | RESTRICT       |
| exam → payment                               | 1-to-many  | 1:N         | RESTRICT       |
| candidate → exam_attempt                     | 1-to-many  | 1:N         | RESTRICT       |
| candidate → payment                          | 1-to-many  | 1:N         | RESTRICT       |
| candidate → exam_report                      | 1-to-many  | 1:N         | RESTRICT       |
| exam_attempt → attempt_question              | 1-to-many  | 1:N         | CASCADE        |
| exam_attempt → exam_report                   | 1-to-1     | 1:1         | CASCADE        |
| attempt_question → candidate_answer          | 1-to-1     | 1:1         | CASCADE        |
| exam_report → report_topic_breakdown         | 1-to-many  | 1:N         | CASCADE        |
| coupon → coupon_applicability                | 1-to-many  | 1:N         | CASCADE        |
| coupon → payment (nullable)                  | 1-to-many  | 1:N         | SET NULL       |

---

## 5. Indexing Strategy

```sql
-- ── User & Auth ──────────────────────────────────────────────
CREATE UNIQUE INDEX idx_user_email        ON "user"(LOWER(email));
CREATE INDEX idx_user_role               ON "user"(role_id);
CREATE INDEX idx_user_account_status     ON "user"(account_status);
CREATE INDEX idx_candidate_user          ON candidate(user_id);
CREATE INDEX idx_expert_user             ON expert(user_id);

-- ── Test Bank & Content ──────────────────────────────────────
CREATE INDEX idx_test_bank_country       ON test_bank(country, certification_type);
CREATE INDEX idx_topic_test_bank         ON topic(test_bank_id);
CREATE INDEX idx_question_topic          ON question(topic_id);
CREATE INDEX idx_question_expert         ON question(expert_id);
CREATE INDEX idx_question_active         ON question(topic_id) WHERE is_active = TRUE;
CREATE INDEX idx_question_attach_question ON question_attachment(question_id);

-- ── Exam ─────────────────────────────────────────────────────
CREATE INDEX idx_exam_test_bank          ON exam(test_bank_id);
CREATE INDEX idx_exam_status             ON exam(status);
CREATE INDEX idx_exam_composition_exam   ON exam_composition(exam_id);
CREATE INDEX idx_exam_composition_topic  ON exam_composition(topic_id);

-- ── Attempt & Report (CRITICAL — high write/read volume) ─────
CREATE INDEX idx_attempt_candidate       ON exam_attempt(candidate_id);
CREATE INDEX idx_attempt_exam            ON exam_attempt(exam_id);
CREATE INDEX idx_attempt_status          ON exam_attempt(status);
CREATE INDEX idx_attempt_started         ON exam_attempt(started_at DESC);
CREATE INDEX idx_attempt_q_attempt       ON attempt_question(exam_attempt_id);
CREATE INDEX idx_attempt_q_question      ON attempt_question(question_id);
CREATE INDEX idx_attempt_q_flagged       ON attempt_question(exam_attempt_id) WHERE is_flagged = TRUE;
CREATE INDEX idx_report_attempt          ON exam_report(exam_attempt_id);
CREATE INDEX idx_report_candidate        ON exam_report(candidate_id);
CREATE INDEX idx_breakdown_report        ON report_topic_breakdown(report_id);
CREATE INDEX idx_breakdown_topic         ON report_topic_breakdown(topic_id);

-- ── Financial ────────────────────────────────────────────────
CREATE UNIQUE INDEX idx_coupon_code      ON coupon(UPPER(code));
CREATE INDEX idx_coupon_expires          ON coupon(expires_at);
CREATE INDEX idx_payment_candidate       ON payment(candidate_id);
CREATE INDEX idx_payment_exam            ON payment(exam_id);
CREATE INDEX idx_payment_status          ON payment(status);
CREATE INDEX idx_payment_coupon          ON payment(coupon_id) WHERE coupon_id IS NOT NULL;

-- ── Support ──────────────────────────────────────────────────
CREATE INDEX idx_notification_user       ON notification(user_id);
CREATE INDEX idx_notification_unread     ON notification(user_id) WHERE is_read = FALSE;
CREATE INDEX idx_audit_log_user          ON audit_log(user_id);
CREATE INDEX idx_audit_log_entity        ON audit_log(entity_type, entity_id);
CREATE INDEX idx_audit_log_created       ON audit_log(created_at DESC);
CREATE INDEX idx_feedback_question       ON feedback(question_id);
```

---

## 6. Partitioning Strategy

For high-volume tables, range partitioning by date is applied:

```sql
-- attempt_question: partitioned monthly (highest volume table)
CREATE TABLE attempt_question (
    ...
) PARTITION BY RANGE (created_at);

CREATE TABLE attempt_question_2025_01 PARTITION OF attempt_question
    FOR VALUES FROM ('2025-01-01') TO ('2025-02-01');
-- ... (new partition created monthly)

-- audit_log: partitioned monthly
CREATE TABLE audit_log (
    ...
) PARTITION BY RANGE (created_at);
```

**Why partition `attempt_question`?**
This is the highest-write table. During exam windows, hundreds of rows may be inserted
simultaneously. Monthly partitions enable efficient archiving and fast queries on
recent data.

---

## 7. Data Integrity Rules

| Rule                                         | Enforcement                                   |
|----------------------------------------------|-----------------------------------------------|
| question never hard-deleted if in attempt    | Application-level check before DELETE         |
| attempt_question immutable after completion  | Application-level guard on status check       |
| payment immutable after Completed            | Application-level guard; no UPDATE issued     |
| audit_log append-only                        | No UPDATE/DELETE permissions on table         |
| coupon count incremented atomically          | `UPDATE coupon SET count = count + 1 WHERE id = ? AND count < max_total_uses` |
| exam_report generated once only             | UNIQUE constraint on exam_attempt_id          |
| user email case-insensitive uniqueness       | Unique index on LOWER(email)                  |
| coupon code case-insensitive uniqueness      | Unique index on UPPER(code)                   |
| Disabled/Suspended users blocked at login   | Application-level check in AuthService        |

---

## 8. Redis Session Schema (Non-relational)

Redis is used as a **fast session cache** during active exam attempts only.
PostgreSQL `attempt_question` is always the **source of truth**.

### Key Design

| Redis Key                          | Type   | TTL           | Value                                               |
|------------------------------------|--------|---------------|-----------------------------------------------------|
| `exam_session:{attempt_id}`        | Hash   | exam duration | `{ currentQuestionIndex, examId, candidateId, status }` |
| `exam_timer:{attempt_id}`          | String | exam duration | Remaining seconds as integer                        |
| `exam_autosave:{attempt_id}`       | Hash   | exam duration + 30min | `{ questionId: answerText, ... }`         |
| `exam_flags:{attempt_id}`          | Set    | exam duration | Set of flagged question IDs                         |

### Write Flow (per answer selection)
```
Candidate selects answer
    ↓
1. HSET exam_autosave:{attempt_id} {questionId} {answerText}   ← instant, Redis
    ↓
2. Async: INSERT/UPDATE attempt_question + candidate_answer     ← PostgreSQL
    ↓
3. Confirm persistence (background)
```

### Resume Flow (browser refresh)
```
Candidate reconnects
    ↓
1. GET exam_attempt WHERE id = {attempt_id}
    ↓
2. HGETALL exam_autosave:{attempt_id}
    ↓
IF Redis key exists: resume from Redis (fastest path)
IF Redis key expired: resume from PostgreSQL attempt_question rows
```

### Completion Flow
```
Candidate submits
    ↓
1. Final Redis → PostgreSQL sync (flush any buffered answers)
    ↓
2. UPDATE exam_attempt SET status = 'Completed', completed_at = NOW()
    ↓
3. DEL exam_session:{attempt_id}, exam_timer:{attempt_id},
       exam_autosave:{attempt_id}, exam_flags:{attempt_id}
    ↓
4. Enqueue background job: GenerateExamReport({attempt_id})
```

---

## 9. Database Design Decisions

| Decision                              | Rationale                                                                   |
|---------------------------------------|-----------------------------------------------------------------------------|
| UUID primary keys                     | Globally unique, safe for distributed systems, no sequential guessing       |
| JSONB for report fields               | Flexible structure for recommendations and flagged questions without joins   |
| Pre-generated EXAM_REPORT             | Avoids expensive real-time aggregation under load; immutable historical record |
| Separate CANDIDATE_ANSWER entity      | Clean separation of expert content (correct answer) from candidate submission|
| COUPON_APPLICABILITY polymorphic table| Extensible without schema changes; supports future target types             |
| QUESTION_ATTACHMENT separate table    | Supports multiple attachments per question; multilingual and accessible     |
| Redis write-through pattern           | Speed for active exams + durability via PostgreSQL fallback                 |
| Soft-delete on question               | Questions referenced in completed attempts cannot be hard-deleted           |
| Append-only AUDIT_LOG                 | Compliance and non-repudiation; no modification of historical actions       |
| snake_case naming                     | PostgreSQL convention; consistent with EF Core Npgsql provider defaults     |
| TIMESTAMPTZ everywhere                | Timezone-aware timestamps; critical for Qatar/UAE/global multi-timezone use |

---

## 10. Entity Relationship Summary

```
user_role ──(1:N)──► user ──(1:1)──► candidate ──(1:N)──► exam_attempt ──(1:N)──► attempt_question
                      │                   │                      │                        │
                      │                   └──(1:N)──► payment    └──(1:1)──► exam_report  └──(1:1)──► candidate_answer
                      │                                  │                        │
                      └──(1:1)──► expert                 └── coupon ◄── coupon_applicability
                                    │
                          test_bank ◄──(1:N)── topic ──(1:N)──► question ──(1:1)──► question_answer
                              │                                       │
                              └──(1:N)──► exam ──(1:N)──► exam_composition     └──(1:N)──► question_attachment
                                                                                └──(1:N)──► feedback

exam_report ──(1:N)──► report_topic_breakdown
user ──(1:N)──► notification
user ──(1:N)──► audit_log
```

---

*Document generated from ProExam Simulator design session.*  
*Version 2.0 | Author: Karam Khalid | Status: Approved for Development*
