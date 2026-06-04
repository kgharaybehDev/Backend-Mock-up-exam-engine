# Phase 4 Batch 2 — TestBank / Topic / Question Controllers

## Status: ✅ Complete

### What was built

| Component             | Files | Description |
|-----------------------|-------|-------------|
| **TestBankController** | `ProExam.API/Controllers/TestBankController.cs` | 6 endpoints: list (paginated, filterable), get, create, update, delete. Covers `GET/POST/PUT/DELETE /api/v1/test-banks` and `GET /api/v1/test-banks/{id}` with nested topic data. |
| **TopicController** | `ProExam.API/Controllers/TopicController.cs` | 5 endpoints: list, create, update, delete under `/api/v1/test-banks/{testBankId}/topics`. Validates test bank existence. |
| **QuestionController** | `ProExam.API/Controllers/QuestionController.cs` | 7 endpoints: list by topic (paginated, filtered by difficulty), get (with attachments), create, update, soft-delete, add/remove attachment. Routes are flat at `api/v1/topics/{topicId}/questions` and `api/v1/questions/{questionId}`. |

### New DTOs
- `CreateTestBankDto`, `UpdateTestBankDto` — TestBank CRUD
- `CreateTopicDto`, `UpdateTopicDto` — Topic CRUD under a test bank
- `CreateAttachmentDto` — Attachment creation on a question

### New Validators
- `CreateTestBankValidator` — name (required, max 200), country (required, max 100), certificationType (required, max 100)
- `CreateTopicValidator` — name (required, max 150)
- `CreateAttachmentValidator` — filePathUrl (required, max 500), fileType (must be valid enum), displayOrder (>= 0)

### New Service Interface & Implementation
- `ITopicService` / `TopicService` — CRUD for topics scoped to a test bank

### Updated Services
- `ITestBankService` / `TestBankService` — added `GetAllAsync(country, certType, page, pageSize)`, `GetTopicsAsync()`
- `IQuestionService` / `QuestionService` — added `GetByTopicIdAsync()`, `AddAttachmentAsync()`, `RemoveAttachmentAsync()`

### New Repository
- `IQuestionAttachmentRepository` / `QuestionAttachmentRepository` — attachment management

### DI Updates
- `Application.DependencyInjection` — registered `ITestBankService`, `ITopicService`, `IQuestionService`
- `Infrastructure.DependencyInjection` — registered `IQuestionAttachmentRepository`

### Security / Auth
- `[Authorize(Roles = "Admin,Expert")]` on all test bank, topic, and question endpoints
- `[Authorize(Roles = "Admin")]` on delete operations (test bank, topic, question soft-delete)
- `User.GetUserId()` extracted from JWT for question creation (expertId)
- `includeInactive` flag + `isAdmin` check on question list — only admins can see inactive questions
- Rate limiting: all endpoints fall under the 100 req/min/user default policy

### Build
- **0 errors, 0 warnings** on `dotnet build`

### Next: Batch 3
- ExamController, ExpertController, PaymentController, remaining controllers
