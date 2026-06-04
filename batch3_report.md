# Phase 4 Batch 3 — Core Exam Engine

## Status: ✅ Complete

### Controllers Created

| Controller | Endpoints | Auth |
|---|---|---|
| **ExamController** | 8 endpoints: `GET /api/v1/exams` (list published, paginated, filterable), `GET /api/v1/exams/{id}` (detail with composition + purchase status), `POST /api/v1/exams` (create), `PUT /api/v1/exams/{id}` (update), `PUT /api/v1/exams/{id}/publish` (Admin), `PUT /api/v1/exams/{id}/archive` (Admin), `DELETE /api/v1/exams/{id}` (Admin, Draft-only), `GET /api/v1/exams/{id}/attempts` (Admin/Expert) | Mixed (Public→Admin) |
| **AttemptController** | 6 endpoints: `POST /api/v1/exams/{id}/start` (start), `GET /api/v1/attempts/{id}` (resume), `PUT /api/v1/attempts/{id}/questions/{aqId}/answer` (autosave), `PUT /api/v1/attempts/{id}/questions/{aqId}/flag` (flag), `POST /api/v1/attempts/{id}/submit` (submit), `POST /api/v1/attempts/{id}/abandon` (Admin) | Candidate/Admin |
| **ReportController** | 1 endpoint: `GET /api/v1/reports/{attemptId}` (get report, returns 202 when generating) | Candidate/Admin/Expert |

### New Service: IAttemptService / AttemptService

**StartExamAsync:**
- Validates exam is Published
- Validates candidate has a Completed payment for this exam
- Rejects if an InProgress attempt already exists
- Creates `ExamAttempt` + randomly selects questions per composition rules
- Initializes Redis `exam_session:{attemptId}` with timer data
- Returns questions with attachments (no correct answers)

**ResumeAttemptAsync:**
- Validates ownership and attempt is InProgress
- Calculates `remainingSeconds` from startedAt + duration - elapsed
- Reads saved answers from Redis `exam_autosave:{attemptId}` and flags from `exam_flags:{attemptId}`
- Falls back to PostgreSQL values if Redis keys expired

**AutosaveAnswerAsync:**
- Validates ownership and InProgress status
- **Linear navigation check:** prevents answering questions ahead of the highest-answered-or-flagged index + 1
- **Free navigation:** allows any question order
- Saves to Redis `exam_autosave:{attemptId}` (lightning-fast, no DB write)

**FlagQuestionAsync:**
- Persists flag state to BOTH Redis (`exam_flags:{attemptId}`) and PostgreSQL
- Idempotent

**SubmitAttemptAsync:**
- Merges `finalAnswers` from the request body over Redis autosaved answers (handles last-moment changes)
- Scores all answers against `question.CorrectAnswer` (case-insensitive comparison)
- Calculates `score` percent and `passed` (>= exam.passScore)
- Sets `AttemptStatus.Completed` + `CompletedAt` + `TotalTimeSeconds`
- **Enqueues `IReportService.GenerateReportAsync` via Hangfire `IBackgroundJobClient`** after save
- Cleans up Redis keys: `exam_autosave`, `exam_flags`, `exam_session`
- Returns `202 Accepted` with `reportStatus: "generating"`

**AbandonAttemptAsync:**
- Admin only
- Sets status to Abandoned (no score recorded)
- Cleans up Redis keys

### Updated Service: IExamService / ExamService

- Added: `UpdateExamAsync`, `PublishExamAsync`, `ArchiveExamAsync`, `DeleteExamAsync`, `GetExamAttemptsAsync`
- Rewrote `GetPublishedExamsAsync` with pagination + purchase status per candidate
- Rewrote `GetExamByIdAsync` with composition + purchase status + attempt count
- `CreateExamAsync` now validates topic existence within test bank and sufficient active questions
- Business rules enforced: no composition changes with InProgress attempts, no Archived edits, Draft-only delete

### Updated Service: IReportService / ReportService

- `GetReportByAttemptIdAsync` now:
  - Accepts any `userId` (Candidate, Admin, or Expert)
  - Allows Admin/Expert (roleId <= 2) to view any report
  - Returns `ReportQueryResult` with `ReportStatus.Generating` (no report yet) → controller returns 202
  - Returns `ReportStatus.Ready` with full `ExamReportDto` → controller returns 200
- Added `FlaggedQuestionDto` to report with question body, correct answer, and explanation
- `GenerateReportAsync` changed to `async Task` (fire-and-forget for Hangfire)

### Redis Integration

| Key Pattern | Purpose | Set By | Read/Deleted By |
|---|---|---|---|
| `exam_session:{attemptId}` | Timer + attempt metadata | Start | Resume (read), Submit/Abandon (delete) |
| `exam_autosave:{attemptId}` | Answer state (Dictionary<aqId, answerText>) | Autosave | Resume (read), Submit (read+delete), Abandon (delete) |
| `exam_flags:{attemptId}` | Flag state (Dictionary<aqId, bool>) | Flag | Resume (read), Submit/Abandon (delete) |

### New DTOs (12 files)
- `AttemptStartDto`, `AttemptQuestionDto`, `AttemptAttachmentDto` — start response
- `AttemptResumeDto`, `ResumeQuestionDto` — resume response
- `AttemptSubmitResultDto` — submit response
- `AutosaveRequestDto`, `FlagRequestDto`, `SubmitFinalDto`, `FinalAnswerSubmission` — request bodies
- `ExamListItemDto`, `ExamDetailDto`, `ExamCompositionInfo` — exam list/detail
- `AttemptSummaryDto` — exam attempt list item
- `ReportQueryResult`, `FlaggedQuestionDto` — report query

### Key Design Decisions

1. **Hangfire enqueue after commit:** `SaveChangesAsync` completes before `Enqueue`, ensuring the Completed attempt is visible to the background job
2. **Linear navigation via Redis:** The highest answered/flagged order index is tracked via Redis contents; no separate DB field needed
3. **202 Accepted pattern:** Both Submit and Report endpoints return 202 to indicate async report generation
4. **Hangfire.Core in Application layer:** Added `Hangfire.Core` 1.8.17 NuGet for `IBackgroundJobClient` (lightweight; only abstractions)

### Build
- **0 errors, 0 warnings**
- NuGet added: `Hangfire.Core` 1.8.17 to `ProExam.Application`

### Next: Batch 4
- ExpertController, PaymentController, CouponController, NotificationController, AdminController
