# Codebase Sanity Report — `Backend-Mock-up-exam-engine`

---

## 1. Database & Migrations Status

### Core Tables (22 tables total, mapped via EF Core Configurations)

| Table | Entity | Key Fields |
|---|---|---|
| `user` | `User` | id, email, password_hash, role_id, account_status |
| `candidate` | `Candidate` | user_id, specialization, certification_target, country |
| `expert` | `Expert` | user_id, expertise_areas, is_verified |
| `test_bank` | `TestBank` | name, country, certification_type, **is_active**, created_by |
| `topic` | `Topic` | test_bank_id, name, **is_active**, total_questions |
| `question` | `Question` | topic_id, expert_id, body, question_type, difficulty_level, **is_active**, correct_answer |
| `question_option` | `QuestionOption` | question_id, option_letter, option_text, is_correct, display_order |
| `question_answer` | `QuestionAnswer` | expert model answers linked to questions |
| `question_attachment` | `QuestionAttachment` | file_path_url, file_type, alt_text for image/media attachments |
| `exam` | `Exam` | test_bank_id, title, duration_minutes, pass_score, navigation_type, status, price |
| `exam_composition` | `ExamComposition` | exam_id, topic_id, question_count |
| `exam_attempt` | `ExamAttempt` | candidate_id, exam_id, score, passed, total_time_seconds, status, started_at, completed_at |
| `attempt_question` | `AttemptQuestion` | exam_attempt_id, question_id, candidate_answer_id, order_index, **time_spent_seconds**, is_correct, **is_flaggged** |
| `candidate_answer` | `CandidateAnswer` | attempt_question_id, answer_text, is_correct, **time_spent_seconds**, submitted_at |
| `exam_report` | `ExamReport` | exam_attempt_id, flagged_questions (JSON), recommendations (JSON) |
| `report_topic_breakdown` | `ReportTopicBreakdown` | report_id, topic_id, correct_count, incorrect_count, score_percent, **time_spent_seconds** |
| `payment` | `Payment` | candidate_id, exam_id, amount, status, hyperpay_id |
| `coupon` / `coupon_applicability` | Coupon system with discount logic | |
| `notification` / `audit_log` / `feedback` | Support entities | |

### Time-Spent Tracking — **Confirmed Present**

Three migrations exist:
1. **InitialCreate** (`20260603035701`) — All core tables
2. **AddTimeSpentSecondsToCandidateAnswer** (`20260605031132`) — Added `time_spent_seconds` column to `candidate_answer`
3. **AddIsActiveToTestBankAndTopic** (`20260606001434`) — Added `is_active` to `test_bank` and `topic`

The `AttemptQuestion.TimeSpentSeconds` field was present from InitialCreate. The `CandidateAnswer.TimeSpentSeconds` was added in the second migration. Both are actively used in report generation and scoring.

### No Global Query Filters (`HasQueryFilter`)

None of the 22 `IEntityTypeConfiguration` classes implement `HasQueryFilter`. There are **no global query filters** for `IsActive` on any entity. This means:
- The `BaseRepository.GetAllAsync()` returns ALL records regardless of `IsActive`
- The `QuestionRepository.GetByTopicIdAsync()` returns ALL questions (active + inactive) for the topic
- There is a separate `GetActiveByTopicIdAsync()` method used only by the exam engine (attempt start) to filter active questions

**Implication for Admin:** Admin controllers using `_repository.GetAllAsync()` already see all records, including inactive ones. No bypass mechanism is needed because there's no global filter to bypass.

---

## 2. Admin CMS Endpoints (Phase 7/8 Fixes)

### Controllers Present

| Controller | Route | Auth |
|---|---|---|
| `AdminTestBankController` | `api/v1/admin/testbanks` | `[Authorize(Roles = "Admin")]` |
| `AdminTopicController` | `api/v1/admin/topics` | `[Authorize(Roles = "Admin")]` |
| `AdminQuestionController` | `api/v1/admin/questions` | `[Authorize(Roles = "Admin")]` |
| `AdminController` | (legacy/admin general) | — |

### Key Routes Verified

| Route | Controller | Status |
|---|---|---|
| `PATCH /api/v1/admin/testbanks/{id}/toggle` | AdminTestBankController | ✅ Present (line 137) |
| `PATCH /api/v1/admin/testbanks/{id}/restore` | AdminTestBankController | ✅ Present (line 160) |
| `PATCH /api/v1/admin/topics/{topicId}/toggle` | AdminTopicController | ✅ Present (line 179) |
| `PATCH /api/v1/admin/topics/{topicId}/restore` | AdminTopicController | ✅ Present (line 202) |
| `GET /api/v1/admin/topics` | AdminTopicController | ✅ Present (line 27) |
| `GET /api/v1/admin/topics/{topicId}` | AdminTopicController | ✅ Present (line 63) |
| `GET /api/v1/admin/testbanks/{testBankId}/topics` | AdminTopicController | ✅ Present (line 85, `~` override route) |
| `GET /api/v1/admin/questions` | AdminQuestionController | ✅ Present (line 36) |
| `GET /api/v1/admin/questions/by-topic/{topicId}` | AdminQuestionController | ✅ Present (line 98) |
| `GET /api/v1/admin/questions/{questionId}` | AdminQuestionController | ✅ Present (line 157) |
| `PATCH /api/v1/admin/questions/{questionId}/restore` | AdminQuestionController | ✅ Present (line 218) |

### How Admin Controllers Query

Admin controllers inject both the `Service` interface and the `Repository` interface. For GET/list operations, they **call repositories directly** (`_topicRepository.GetAllAsync()`, `_questionRepository.GetAllAsync()`, `_testBankRepository.GetAllAsync()`). This means:

- **No service-layer filtering** is applied for read operations
- Since there are **no global query filters**, `GetAllAsync()` (via `BaseRepository`) returns **all records** — both `IsActive = true` and `IsActive = false`
- Admin controllers handle the full list in memory, applying only pagination/filtering on the DTO level
- The soft-delete is enforced at the **Delete** endpoint, which calls `_testBankService.DeleteAsync()` / `_questionService.SoftDeleteAsync()` (sets `IsActive = false` rather than hard-deleting)

---

## 3. Data Seeding & CORS

### DataSeeder (`ProExam.Infrastructure/Persistence/Seed/DataSeeder.cs`)

- **Guard:** Only seeds if the `user` table is empty (`if (await context.Users.AnyAsync()) return;`)
- **Conditional execution:** Runs only in `Development` environment (gated in `Program.cs` line 186)
- **Seeded entities:**
  - **3 Users:** Admin (`admin@proexam.com` / `Admin1234!`), Expert (`expert@proexam.com` / `Expert1234!`), Candidate (`kgharaybehdev@gmail.com` / `Test1234!`)
  - **Expert profile** (Sarah Ahmed, PhD Nursing) + **Candidate profile** (Karam, QCHP target)
  - **3 Test Banks:** QCHP RN, DHA/HAAD, NCLEX-RN
  - **6 Topics** (2 per test bank)
  - **20 Questions** (17 regular MCQ + 1 image-based) — all `QuestionType.MultipleChoice`, seeded with proper `QuestionOption` records parsed from HTML `<li>` tags
  - **1 QuestionAttachment** (image)
  - **QuestionAnswers** (expert model answers)
  - **3 Exams** with **6 ExamCompositions** linking topics to exams
  - **3 Payments** (Completed status, linking candidate to all 3 exams)

### CORS Configuration (`Program.cs` lines 53–61)

```csharp
options.AddPolicy("AllowAngularApp", policy =>
{
    policy.WithOrigins("http://localhost:4200")
          .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
          .AllowAnyHeader();
});
```

- **Origin:** `http://localhost:4200` (Angular dev server) ✅
- **Methods:** Explicitly lists `GET`, `POST`, `PUT`, `PATCH`, `DELETE` — **PATCH is included** ✅
- **Headers:** `AllowAnyHeader()` ✅

---

## 4. Next Steps & Structural Gaps

### Exam Engine / Attempt Processing — Current State

The full flow is implemented and functioning:

1. **Start Exam** (`POST /api/v1/exams/{id}/start`) — `AttemptService.StartExamAsync()`
   - Validates payment, checks existing attempts, creates `ExamAttempt`, randomly selects questions per `ExamComposition`, stores session in Redis cache
2. **Resume Exam** (`GET /api/v1/exams/{id}/resume`) — `AttemptService.ResumeAttemptAsync()`
   - Restores saved answers/flags from Redis, calculates remaining time
3. **Autosave** (`POST /api/v1/exams/{attemptId}/autosave`) — Stores answers in Redis
4. **Flag Question** (`POST /api/v1/exams/{attemptId}/flag`) — Toggles `IsFlagged` in DB + Redis
5. **Submit Exam** (`POST /api/v1/exams/{attemptId}/submit`) — `AttemptService.SubmitAttemptAsync()`
   - Grades answers (string comparison against `question.CorrectAnswer`), calculates score %, updates `ExamAttempt`, persists `CandidateAnswer` records, enqueues Hangfire background job for report generation
6. **Report Generation** (Hangfire background job) — `ReportService.GenerateReportAsync()`
   - Aggregates topic breakdowns (correct/incorrect per topic, time spent), generates recommendations JSON, persists `ExamReport` + `ReportTopicBreakdown` records
7. **Get Report** (`GET /api/v1/reports/{attemptId}`) — Returns full report or "generating" status
8. **Get Report Questions** (`GET /api/v1/reports/{attemptId}/questions`) — Paginated question review with optional status filter (`correct`/`incorrect`/`flagged`)

### Identified Gaps & Considerations

| Area | Status | Notes |
|---|---|---|
| **Scoring logic** | ✅ Complete | Compares answer text against `question.CorrectAnswer` (case-insensitive) |
| **Topic-based performance** | ✅ Complete | `ReportTopicBreakdown` records aggregated by topic in report generation |
| **Time analytics** | ✅ Complete | Min/Max/Avg time, topic-level time, recommendation engine for time management |
| **Flagged questions** | ✅ Complete | Tracked in `attempt_question.is_flaggged`, returned in report |
| **Payment gating** | ✅ Complete | Purchase validation on exam start |
| **Question type differentiation** | ✅ Working | MCQ with options vs. potential text-based — though the grading currently uses a single `CorrectAnswer` string comparison |
| **Multiple correct answers** | ❌ Not implemented | Questions with "Select all that apply" still use single `CorrectAnswer`; no multi-select grading logic |
| **Free-text / Essay grading** | ❌ Not implemented | No NLP or manual review workflow for non-MCQ question types |
| **Exam attempt abandon (timer expiry)** | ⚠️ Basic | `AbandonAttemptAsync()` exists and is callable, but no automatic timer-based abandonment when session TTL expires |
| **Admin scoring override** | ❌ Not implemented | No admin endpoint to manually adjust scores or override `Passed` status |
| **Coupon/payment discount application** | ⚠️ Schema exists | `Coupon` and `CouponApplicability` entities are present but usage in exam start flow isn't integrated (payments are seeded as pre-completed) |
