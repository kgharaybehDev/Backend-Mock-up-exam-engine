# Changelog: Report API Enhancements

## Overview

Enhanced the Exam Report API (`GET /api/v1/reports/{attemptId}` and `GET /api/v1/reports/{attemptId}/questions`) with per-question and exam-level analytics, fixed a missing data field (`TotalQuestions` in topic breakdowns), and resolved attachment delivery inconsistency between the report and active-session endpoints.

---

## Bug Fixes

### Missing `TotalQuestions` in Topic Breakdown

**Issue:** The `TopicBreakdownDto` did not expose a `TotalQuestions` field. The frontend table showing topic performance had no way to display the denominator per topic.

**Fix (3 files):**

- **`TopicBreakdownDto.cs`** — Added `TotalQuestions` property.
- **`ReportService.cs`** (two paths):
  - **Persisted path** (pre-computed `ReportTopicBreakdown`): Set `TotalQuestions = tb.CorrectCount + tb.IncorrectCount` — derived at read time since the entity stores only correct/incorrect counts.
  - **Fallback path** (computed on-the-fly during report generation): Set `TotalQuestions = total` where `total = group.Count()`.
- **`ReportController.cs`** — Added `totalQuestions = t.TotalQuestions` to the anonymous type mapping.

**Result:** Every topic breakdown now includes `"totalQuestions": 50` (or the actual per-topic question count).

---

## Features & Analytics Added

### Per-Question Difficulty Level

**Files:** `ExamReportDto.cs` (PerQuestionDetailDto), `ReportService.cs` (GetQuestionsByAttemptIdAsync), `ReportController.cs`

Each question in the paginated questions response now includes `difficultyLevel` (int 1–3). The value is read directly from `Question.DifficultyLevel` and requires no additional computation.

### Exam-Level Performance Averages

**Files:** `ExamReportDto.cs`, `ReportService.cs` (GetReportByAttemptIdAsync), `ReportController.cs`

Two new aggregate fields in the main report response:

| Field | Type | Description |
|---|---|---|
| `avgTimeCorrectAnswersSeconds` | `int` | Mean time (seconds) spent on questions answered correctly. Calculated by filtering `attemptQuestions` where `IsCorrect == true` and `TimeSpentSeconds > 0`, then averaging. |
| `avgTimeIncorrectAnswersSeconds` | `int` | Mean time (seconds) spent on questions answered incorrectly or left unanswered. Same calculation for the `IsCorrect == false` subset. |

### Difficulty Breakdowns Array

**Files:** `DifficultyBreakdownDto` (new class), `ExamReportDto.cs`, `ReportService.cs` (GetReportByAttemptIdAsync)

New `difficultyBreakdowns` array in the main report response. Each entry:

```json
{
  "level": 1,
  "levelName": "Easy",
  "correctCount": 5,
  "totalQuestions": 20,
  "scorePercent": 25.0
}
```

**Calculation logic:** Attempt questions are grouped by `Question.DifficultyLevel` (1–3). For each group, `totalQuestions` = group count, `correctCount` = count where `IsCorrect == true`, `scorePercent` = `(correctCount / totalQuestions) * 100`. Level names are mapped: 1 → "Easy", 2 → "Medium", 3 → "Hard".

**Implementation location:** `ReportService.cs` lines ~169–198, computed between the flagged-questions section and the return statement. Uses the already-loaded `questions` dictionary so no additional database queries are needed.

---

## Attachments Resolution

### Missing Attachments in Report Questions Endpoint

**Issue:** The resume/start endpoints included `List<AttemptAttachmentDto> Attachments` per question, but `GET /reports/{attemptId}/questions` did not. Any question with image or document attachments (e.g., wound-stage image) would render in the report but without the structured attachment metadata.

**Fix (4 files):**

- **`IQuestionAttachmentRepository.cs`** — Added `GetByQuestionIdsAsync(IEnumerable<Guid> questionIds)` for batch loading, matching the pattern used by `IQuestionOptionRepository`.
- **`QuestionAttachmentRepository.cs`** — Implemented the batch query: `_dbSet.Where(qa => questionIds.Contains(qa.QuestionId))`.
- **`PerQuestionDetailDto`** — Added `List<AttemptAttachmentDto> Attachments` property.
- **`ReportService.cs` (GetQuestionsByAttemptIdAsync):**
  - Injected `IQuestionAttachmentRepository`.
  - Batch-loads attachments via `GetByQuestionIdsAsync(questionIds)` and groups by `QuestionId`.
  - Per-question loop maps to `AttemptAttachmentDto` using the same fields as the resume endpoint (`FilePathUrl`, `FileType`, `DisplayOrder`, `AltText`, `LanguageCode`).
- **`ReportController.cs`** — Added `attachments` array with nested fields to the anonymous type mapping.

**Result:** The questions endpoint now returns attachments structurally identical to the resume endpoint.

---

## Updated JSON Contracts

### Main Report: `GET /api/v1/reports/{attemptId}`

New fields shown with arrows:

```json
{
  "reportId": "guid",
  "attemptId": "guid",
  "examTitle": "50 Math Addition Questions",
  "score": 2,
  "passed": false,
  "passScore": 70,
  "avgTimeCorrectAnswersSeconds": 12,       // ← NEW
  "avgTimeIncorrectAnswersSeconds": 11,      // ← NEW
  "topicBreakdowns": [
    {
      "topicName": "Basic Addition",
      "correctCount": 1,
      "incorrectCount": 49,
      "scorePercent": 2.0,
      "timeSpentSeconds": 35,
      "totalQuestions": 50                    // ← FIXED (was missing)
    }
  ],
  "difficultyBreakdowns": [                  // ← NEW
    {
      "level": 1,
      "levelName": "Easy",
      "correctCount": 1,
      "totalQuestions": 50,
      "scorePercent": 2.0
    }
  ],
  "flaggedQuestions": [],
  "generatedAt": "2026-06-13T..."
}
```

### Paginated Questions: `GET /api/v1/reports/{attemptId}/questions?page=1&pageSize=2`

```json
{
  "items": [
    {
      "orderIndex": 1,
      "questionBody": "<div class=\"question-body\"><p>What is 8 + 61?</p></div>",
      "options": [
        { "optionLetter": "A", "optionText": "52", "displayOrder": 1 },
        { "optionLetter": "B", "optionText": "55", "displayOrder": 2 },
        { "optionLetter": "C", "optionText": "69", "displayOrder": 3 },
        { "optionLetter": "D", "optionText": "65", "displayOrder": 4 }
      ],
      "yourAnswer": "C",
      "correctAnswer": "C",
      "timeSpentSeconds": 12,
      "isFlagged": false,
      "isCorrect": true,
      "topicName": "Basic Addition",
      "explanation": "8 + 61 = 69",
      "difficultyLevel": 1,                // ← NEW
      "attachments": []                    // ← NEW (fixed omission)
    }
  ],
  "totalCount": 50,
  "totalPages": 25,
  "currentPage": 1,
  "pageSize": 2
}
```

---

## Files Modified Summary

| File | Change Type |
|---|---|
| `ProExam.Domain/Interfaces/Repositories/IQuestionAttachmentRepository.cs` | Added batch query method |
| `ProExam.Infrastructure/Persistence/Repositories/QuestionAttachmentRepository.cs` | Implemented batch query |
| `ProExam.Application/Reports/DTOs/TopicBreakdownDto.cs` | Added `TotalQuestions` |
| `ProExam.Application/Reports/DTOs/ExamReportDto.cs` | Added analytics fields, `DifficultyBreakdownDto`, `DifficultyLevel` + `Attachments` on `PerQuestionDetailDto` |
| `ProExam.Application/Reports/Services/ReportService.cs` | Injected attachment repo, computed analytics, populated new DTO fields |
| `ProExam.API/Controllers/ReportController.cs` | Mapped all new fields in anonymous type responses |
