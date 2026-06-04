# ProExam Simulator — API Design Specification
# Phase 4 Blueprint

**Version:** 1.0  
**Author:** Karam Khalid (reviewed by Agent Council)  
**Status:** Ready for Implementation  
**Base URL:** `/api/v1`  
**Auth:** JWT Bearer Token (Authorization: Bearer {token})  
**Error Format:** RFC 7807 ProblemDetails  
**Response Envelope:** `ApiResponse<T>` for all success responses  

---

## Global Conventions

### Success Response Envelope
```json
{
  "success": true,
  "data": { },
  "meta": {
    "timestamp": "2026-06-03T10:00:00Z",
    "requestId": "uuid-correlation-id"
  }
}
```

### Error Response (ProblemDetails — RFC 7807)
```json
{
  "type": "https://proexam.io/errors/validation-error",
  "title": "Validation Failed",
  "status": 422,
  "detail": "One or more fields are invalid.",
  "instance": "/api/v1/exams/start",
  "errors": {
    "field": ["error message"]
  }
}
```

### Standard HTTP Status Codes Used
| Code | Meaning                         |
|------|---------------------------------|
| 200  | OK                              |
| 201  | Created                         |
| 204  | No Content                      |
| 400  | Bad Request (malformed input)   |
| 401  | Unauthorized (no/invalid token) |
| 403  | Forbidden (wrong role)          |
| 404  | Not Found                       |
| 409  | Conflict (business rule breach) |
| 422  | Unprocessable Entity (validation)|
| 429  | Too Many Requests               |
| 500  | Internal Server Error           |
| 503  | Service Unavailable             |

### Rate Limiting
- Auth endpoints: 5 requests/minute per IP → 429
- All other endpoints: 100 requests/minute per user → 429
- Payment initiation: 3 requests/minute per candidate → 429

---

## Table of Contents

1. [Health & Infrastructure](#1-health--infrastructure)
2. [Authentication](#2-authentication)
3. [Candidates](#3-candidates)
4. [Experts](#4-experts)
5. [Test Banks](#5-test-banks)
6. [Topics](#6-topics)
7. [Questions](#7-questions)
8. [Question Attachments](#8-question-attachments)
9. [Exams](#9-exams)
10. [Exam Attempts](#10-exam-attempts)
11. [Reports](#11-reports)
12. [Payments](#12-payments)
13. [Coupons](#13-coupons)
14. [Notifications](#14-notifications)
15. [Admin — User Management](#15-admin--user-management)
16. [Admin — Audit Logs](#16-admin--audit-logs)
17. [Expert — Feedback](#17-expert--feedback)

---

## 1. Health & Infrastructure

---

### 1.1 Health Check

**Endpoint:** `GET /health`  
**Purpose:** Liveness and readiness probe for load balancers and container orchestration.  
**Roles & Auth:** Public (no token required).  

**Request:** None.  

**Success Response:** `200 OK`
```json
{
  "status": "healthy",
  "checks": {
    "database": "healthy",
    "redis": "healthy"
  },
  "timestamp": "2026-06-03T10:00:00Z"
}
```

**Edge Cases Handled:**
- Checks PostgreSQL connectivity via a lightweight query
- Checks Redis connectivity via PING command

**Error States:**
```
503 Service Unavailable — "One or more dependencies are unhealthy."
  Body: { "status": "unhealthy", "checks": { "database": "unhealthy", "redis": "healthy" } }
```

---

## 2. Authentication

---

### 2.1 Register

**Endpoint:** `POST /api/v1/auth/register`  
**Purpose:** Register a new Candidate user account.  
**Roles & Auth:** Public.  
**Rate Limit:** 5 requests/minute per IP.  

**Request Body:**
```json
{
  "email": "sarah@example.com",
  "password": "SecurePass123!",
  "firstName": "Sarah",
  "lastName": "Ahmed",
  "country": "Qatar",
  "specialization": "Nursing",
  "certificationTarget": "Qatar NCLEX"
}
```

**Validation Rules:**
- email: valid format, max 255 chars
- password: min 8 chars, 1 uppercase, 1 digit, 1 special char
- firstName / lastName: 2–100 chars, no digits
- country: required, max 100 chars

**Success Response:** `201 Created`
```json
{
  "success": true,
  "data": {
    "userId": "uuid",
    "candidateId": "uuid",
    "email": "sarah@example.com",
    "firstName": "Sarah",
    "role": "Candidate"
  }
}
```

**Edge Cases Handled:**
- Email stored as lowercase regardless of input casing
- Automatically creates Candidate profile linked to User
- Does NOT log the user in (separate login step required)

**Error States:**
```
409 Conflict       — "An account with this email address already exists."
422 Unprocessable  — "Password must be at least 8 characters and include
                       an uppercase letter, a digit, and a special character."
422 Unprocessable  — "A valid email address is required."
429 Too Many Req   — "Too many registration attempts. Please try again later."
```

---

### 2.2 Login

**Endpoint:** `POST /api/v1/auth/login`  
**Purpose:** Authenticate a user and issue access + refresh tokens.  
**Roles & Auth:** Public.  
**Rate Limit:** 5 requests/minute per IP.  

**Request Body:**
```json
{
  "email": "sarah@example.com",
  "password": "SecurePass123!"
}
```

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": {
    "accessToken": "eyJhbGci...",
    "refreshToken": "opaque-refresh-token-uuid",
    "expiresIn": 900,
    "tokenType": "Bearer",
    "user": {
      "userId": "uuid",
      "email": "sarah@example.com",
      "firstName": "Sarah",
      "role": "Candidate"
    }
  }
}
```

**Edge Cases Handled:**
- Access token TTL: 15 minutes
- Refresh token TTL: 7 days, stored server-side, rotated on use
- Updates user.last_login on success
- Account lockout: 5 failed attempts → 30-second lockout (doubles each time)
- Identical error message for wrong email vs wrong password (anti-enumeration)

**Error States:**
```
401 Unauthorized   — "Invalid email or password."
  (same message for email-not-found AND wrong-password — prevents enumeration)
403 Forbidden      — "Your account has been disabled. Please contact support."
403 Forbidden      — "Your account has been suspended. Please contact support."
429 Too Many Req   — "Too many login attempts. Please try again in 30 seconds."
```

---

### 2.3 Refresh Token

**Endpoint:** `POST /api/v1/auth/refresh`  
**Purpose:** Exchange a valid refresh token for a new access + refresh token pair.  
**Roles & Auth:** Public (uses refresh token, not access token).  

**Request Body:**
```json
{
  "refreshToken": "opaque-refresh-token-uuid"
}
```

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": {
    "accessToken": "eyJhbGci...",
    "refreshToken": "new-opaque-refresh-token",
    "expiresIn": 900
  }
}
```

**Edge Cases Handled:**
- Old refresh token is immediately invalidated on use (rotation)
- If the same refresh token is used twice (replay attack), BOTH tokens are
  invalidated and the user is force-logged out (suspicious activity)
- Silent refresh from Angular client during active exam must not disrupt exam

**Error States:**
```
401 Unauthorized   — "Invalid or expired refresh token. Please log in again."
401 Unauthorized   — "Refresh token has already been used. Please log in again."
  (replay attack detection — both tokens revoked)
```

---

### 2.4 Logout

**Endpoint:** `POST /api/v1/auth/logout`  
**Purpose:** Invalidate the current refresh token server-side.  
**Roles & Auth:** Any authenticated user (Candidate, Expert, Admin).  

**Request Headers:**
```
Authorization: Bearer {accessToken}
```
**Request Body:**
```json
{
  "refreshToken": "opaque-refresh-token-uuid"
}
```

**Success Response:** `204 No Content`

**Edge Cases Handled:**
- Updates user.last_logout timestamp
- Idempotent: logging out with an already-invalid token still returns 204
- If access token has expired but refresh token is valid, still logs out cleanly

**Error States:**
```
401 Unauthorized   — "Authentication required."
```

---

### 2.5 Register Expert (Admin-initiated)

**Endpoint:** `POST /api/v1/auth/register-expert`  
**Purpose:** Admin creates an Expert account (experts do not self-register).  
**Roles & Auth:** Admin only.  

**Request Body:**
```json
{
  "email": "dr.sarah@example.com",
  "password": "TempPass123!",
  "firstName": "Sarah",
  "lastName": "Al-Rashid",
  "expertiseAreas": "Nursing, Pediatrics",
  "qualifications": "RN, MSN, CCRN"
}
```

**Success Response:** `201 Created`
```json
{
  "success": true,
  "data": {
    "userId": "uuid",
    "expertId": "uuid",
    "email": "dr.sarah@example.com",
    "isVerified": false
  }
}
```

**Edge Cases Handled:**
- Expert starts as is_verified = false
- Admin must separately verify expert (see Admin endpoints)
- Action logged to audit_log

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can create expert accounts."
409 Conflict       — "An account with this email address already exists."
422 Unprocessable  — (same validation rules as register)
```

---

## 3. Candidates

---

### 3.1 Get My Profile

**Endpoint:** `GET /api/v1/candidates/me`  
**Purpose:** Retrieve the authenticated candidate's profile.  
**Roles & Auth:** Candidate only.  

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": {
    "candidateId": "uuid",
    "userId": "uuid",
    "email": "sarah@example.com",
    "firstName": "Sarah",
    "lastName": "Ahmed",
    "country": "Qatar",
    "specialization": "Nursing",
    "certificationTarget": "Qatar NCLEX",
    "createdAt": "2026-01-01T00:00:00Z"
  }
}
```

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
404 Not Found      — "Candidate profile not found."
```

---

### 3.2 Update My Profile

**Endpoint:** `PUT /api/v1/candidates/me`  
**Purpose:** Update the authenticated candidate's profile.  
**Roles & Auth:** Candidate only.  

**Request Body:**
```json
{
  "firstName": "Sarah",
  "lastName": "Ahmed",
  "country": "UAE",
  "specialization": "Nursing",
  "certificationTarget": "UAE DOH Exam"
}
```

**Success Response:** `200 OK` — Updated candidate object.

**Edge Cases Handled:**
- Email is NOT updatable via this endpoint (separate flow)
- Partial updates not supported — full object replacement

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
422 Unprocessable  — field validation errors
```

---

### 3.3 Get My Exam History

**Endpoint:** `GET /api/v1/candidates/me/attempts`  
**Purpose:** Retrieve all exam attempts for the authenticated candidate.  
**Roles & Auth:** Candidate only.  

**Query Parameters:**
```
?status=Completed    (optional: InProgress, Completed, Abandoned)
?page=1              (default 1)
?pageSize=10         (default 10, max 50)
```

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "attemptId": "uuid",
        "examId": "uuid",
        "examTitle": "Qatar NCLEX Simulation",
        "score": 78,
        "passed": true,
        "status": "Completed",
        "startedAt": "2026-01-10T09:00:00Z",
        "completedAt": "2026-01-10T11:30:00Z",
        "hasReport": true
      }
    ],
    "totalCount": 5,
    "page": 1,
    "pageSize": 10
  }
}
```

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
```

---

## 4. Experts

---

### 4.1 Get All Experts

**Endpoint:** `GET /api/v1/experts`  
**Purpose:** List all expert profiles.  
**Roles & Auth:** Admin only.  

**Query Parameters:**
```
?isVerified=true     (optional filter)
?page=1
?pageSize=20
```

**Success Response:** `200 OK` — Paginated list of ExpertDto.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can view all experts."
```

---

### 4.2 Get Expert by ID

**Endpoint:** `GET /api/v1/experts/{expertId}`  
**Purpose:** Get a specific expert's profile.  
**Roles & Auth:** Admin only.  

**Route Parameters:** `expertId` (UUID)

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": {
    "expertId": "uuid",
    "userId": "uuid",
    "firstName": "Sarah",
    "lastName": "Al-Rashid",
    "expertiseAreas": "Nursing, Pediatrics",
    "qualifications": "RN, MSN",
    "isVerified": true,
    "createdAt": "2026-01-01T00:00:00Z"
  }
}
```

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
404 Not Found      — "Expert not found."
```

---

### 4.3 Verify Expert

**Endpoint:** `PUT /api/v1/experts/{expertId}/verify`  
**Purpose:** Admin verifies an expert, allowing them to publish questions/exams.  
**Roles & Auth:** Admin only.  

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": { "expertId": "uuid", "isVerified": true }
}
```

**Edge Cases Handled:**
- Idempotent: verifying an already-verified expert returns 200
- Action logged to audit_log

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can verify experts."
404 Not Found      — "Expert not found."
```

---

### 4.4 Get My Expert Profile

**Endpoint:** `GET /api/v1/experts/me`  
**Purpose:** Expert retrieves their own profile.  
**Roles & Auth:** Expert only.  

**Success Response:** `200 OK` — ExpertDto for the authenticated expert.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
404 Not Found      — "Expert profile not found."
```

---

## 5. Test Banks

---

### 5.1 List Test Banks

**Endpoint:** `GET /api/v1/test-banks`  
**Purpose:** List all test banks.  
**Roles & Auth:** Admin, Expert.  

**Query Parameters:**
```
?country=Qatar
?certificationType=Nursing
?page=1
?pageSize=20
```

**Success Response:** `200 OK` — Paginated list of TestBankDto.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
```

---

### 5.2 Get Test Bank by ID

**Endpoint:** `GET /api/v1/test-banks/{testBankId}`  
**Purpose:** Get a specific test bank with its topics.  
**Roles & Auth:** Admin, Expert.  

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": {
    "testBankId": "uuid",
    "name": "Qatar NCLEX Nursing Bank",
    "country": "Qatar",
    "certificationType": "Nursing",
    "description": "...",
    "topics": [
      { "topicId": "uuid", "name": "General Nursing", "totalQuestions": 1200 },
      { "topicId": "uuid", "name": "Pediatrics", "totalQuestions": 340 }
    ],
    "createdAt": "2026-01-01T00:00:00Z"
  }
}
```

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
404 Not Found      — "Test bank not found."
```

---

### 5.3 Create Test Bank

**Endpoint:** `POST /api/v1/test-banks`  
**Purpose:** Create a new test bank for a country/certification.  
**Roles & Auth:** Admin, Expert (verified only).  

**Request Body:**
```json
{
  "name": "Qatar NCLEX Nursing Bank",
  "country": "Qatar",
  "certificationType": "Nursing",
  "description": "Comprehensive question pool for Qatar nursing licensure."
}
```

**Success Response:** `201 Created` — TestBankDto.

**Edge Cases Handled:**
- Expert must be is_verified = true to create a test bank
- Action logged to audit_log

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only verified experts or admins can create test banks."
409 Conflict       — "A test bank for this country and certification type already exists."
422 Unprocessable  — validation errors
```

---

### 5.4 Update Test Bank

**Endpoint:** `PUT /api/v1/test-banks/{testBankId}`  
**Purpose:** Update test bank metadata.  
**Roles & Auth:** Admin, Expert (verified, owner only).  

**Success Response:** `200 OK` — Updated TestBankDto.

**Edge Cases Handled:**
- country and certificationType cannot be changed if exams exist
  (would orphan existing exams)
- Action logged to audit_log

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "You do not have permission to modify this test bank."
404 Not Found      — "Test bank not found."
409 Conflict       — "Cannot change country or certification type on a test bank
                       that has associated exams."
```

---

### 5.5 Delete Test Bank

**Endpoint:** `DELETE /api/v1/test-banks/{testBankId}`  
**Purpose:** Delete a test bank.  
**Roles & Auth:** Admin only.  

**Success Response:** `204 No Content`

**Edge Cases Handled:**
- Cannot delete if test bank has topics with questions
- Cannot delete if exams reference this test bank
- Action logged to audit_log

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can delete test banks."
404 Not Found      — "Test bank not found."
409 Conflict       — "Cannot delete a test bank that contains questions or exams.
                       Remove all content first."
```

---

## 6. Topics

---

### 6.1 List Topics in Test Bank

**Endpoint:** `GET /api/v1/test-banks/{testBankId}/topics`  
**Purpose:** List all topics within a test bank.  
**Roles & Auth:** Admin, Expert.  

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": [
    { "topicId": "uuid", "name": "General Nursing", "totalQuestions": 1200 },
    { "topicId": "uuid", "name": "Pediatrics", "totalQuestions": 340 }
  ]
}
```

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
404 Not Found      — "Test bank not found."
```

---

### 6.2 Create Topic

**Endpoint:** `POST /api/v1/test-banks/{testBankId}/topics`  
**Purpose:** Add a topic to a test bank.  
**Roles & Auth:** Admin, Expert (verified).  

**Request Body:**
```json
{
  "name": "Pharmacology",
  "description": "Drug classifications, dosage, and side effects."
}
```

**Success Response:** `201 Created` — TopicDto.

**Edge Cases Handled:**
- Topic name must be unique within the test bank
- Action logged to audit_log

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
404 Not Found      — "Test bank not found."
409 Conflict       — "A topic with this name already exists in this test bank."
```

---

### 6.3 Update Topic

**Endpoint:** `PUT /api/v1/test-banks/{testBankId}/topics/{topicId}`  
**Purpose:** Update topic name/description.  
**Roles & Auth:** Admin, Expert.  

**Success Response:** `200 OK` — TopicDto.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
404 Not Found      — "Topic not found."
409 Conflict       — "A topic with this name already exists in this test bank."
```

---

### 6.4 Delete Topic

**Endpoint:** `DELETE /api/v1/test-banks/{testBankId}/topics/{topicId}`  
**Purpose:** Remove a topic from a test bank.  
**Roles & Auth:** Admin only.  

**Success Response:** `204 No Content`

**Edge Cases Handled:**
- Cannot delete if topic has questions (soft-deleted or active)
- Cannot delete if topic is referenced in EXAM_COMPOSITION

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can delete topics."
404 Not Found      — "Topic not found."
409 Conflict       — "Cannot delete a topic that contains questions or
                       is used in exam composition rules."
```

---

## 7. Questions

---

### 7.1 List Questions by Topic

**Endpoint:** `GET /api/v1/topics/{topicId}/questions`  
**Purpose:** List all active questions in a topic.  
**Roles & Auth:** Admin, Expert.  

**Query Parameters:**
```
?difficulty=2        (1=Easy, 2=Medium, 3=Hard)
?page=1
?pageSize=20
?includeInactive=true  (Admin only; includes soft-deleted)
```

**Success Response:** `200 OK` — Paginated list of QuestionDto.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
404 Not Found      — "Topic not found."
```

---

### 7.2 Get Question by ID

**Endpoint:** `GET /api/v1/questions/{questionId}`  
**Purpose:** Get full question details including answer and attachments.  
**Roles & Auth:** Admin, Expert.  

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": {
    "questionId": "uuid",
    "topicId": "uuid",
    "topicName": "General Nursing",
    "expertId": "uuid",
    "body": "<p>A patient presents with...</p>",
    "difficultyLevel": 2,
    "isActive": true,
    "answer": {
      "answerId": "uuid",
      "correctAnswer": "Administer oxygen first",
      "explanation": "Per ABCDE protocol..."
    },
    "attachments": [
      {
        "attachmentId": "uuid",
        "filePathUrl": "https://cdn.proexam.io/...",
        "fileType": "Image",
        "displayOrder": 1,
        "altText": "ECG strip showing sinus tachycardia",
        "languageCode": "en"
      }
    ],
    "createdAt": "2026-01-01T00:00:00Z"
  }
}
```

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
404 Not Found      — "Question not found."
```

---

### 7.3 Create Question

**Endpoint:** `POST /api/v1/topics/{topicId}/questions`  
**Purpose:** Add a new question to a topic.  
**Roles & Auth:** Admin, Expert (verified).  

**Request Body:**
```json
{
  "body": "<p>A patient presents with chest pain...</p>",
  "difficultyLevel": 2,
  "correctAnswer": "Administer oxygen first",
  "explanation": "Per ABCDE assessment protocol, airway and breathing take priority.",
  "attachments": [
    {
      "filePathUrl": "https://cdn.proexam.io/ecg-001.jpg",
      "fileType": "Image",
      "displayOrder": 1,
      "altText": "ECG strip",
      "languageCode": "en"
    }
  ]
}
```

**Edge Cases Handled:**
- HTML in body is sanitized server-side (HtmlSanitizer) before storage
- Creating a question increments topic.total_questions
- correctAnswer and explanation are saved as QuestionAnswer entity
- Attachments are saved as QuestionAttachment entities
- Expert must be is_verified = true

**Success Response:** `201 Created` — Full QuestionDto.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only verified experts or admins can create questions."
404 Not Found      — "Topic not found."
422 Unprocessable  — "Question body is required."
422 Unprocessable  — "Difficulty level must be 1 (Easy), 2 (Medium), or 3 (Hard)."
422 Unprocessable  — "A correct answer is required."
```

---

### 7.4 Update Question

**Endpoint:** `PUT /api/v1/questions/{questionId}`  
**Purpose:** Update question body, difficulty, answer, or explanation.  
**Roles & Auth:** Admin, Expert (question author only; Admin can edit any).  

**Request Body:** Same as Create (full replacement).

**Edge Cases Handled:**
- HTML sanitized on update
- If question is referenced in any InProgress attempt, changes will only
  affect future attempts — existing in-progress attempts are not affected
- Action logged to audit_log

**Success Response:** `200 OK` — Updated QuestionDto.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "You can only edit questions you authored."
404 Not Found      — "Question not found."
```

---

### 7.5 Soft-Delete Question

**Endpoint:** `DELETE /api/v1/questions/{questionId}`  
**Purpose:** Soft-delete a question (sets is_active = false).  
**Roles & Auth:** Admin only.  

**Success Response:** `204 No Content`

**Edge Cases Handled:**
- Never hard-deletes; sets is_active = false
- Decrements topic.total_questions
- If question is in an InProgress exam_attempt, deletion is BLOCKED
- If question is referenced in completed attempts, soft-delete proceeds
  (historical data preserved)
- Action logged to audit_log

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can delete questions."
404 Not Found      — "Question not found."
409 Conflict       — "This question is currently being used in one or more
                       active exam attempts and cannot be deleted."
```

---

## 8. Question Attachments

---

### 8.1 Add Attachment to Question

**Endpoint:** `POST /api/v1/questions/{questionId}/attachments`  
**Purpose:** Add a file attachment to an existing question.  
**Roles & Auth:** Admin, Expert (question author only).  

**Request Body:**
```json
{
  "filePathUrl": "https://cdn.proexam.io/lab-result-002.pdf",
  "fileType": "PDF",
  "displayOrder": 2,
  "altText": "Lab results showing elevated troponin",
  "languageCode": "ar"
}
```

**Success Response:** `201 Created` — AttachmentDto.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "You do not have permission to modify this question."
404 Not Found      — "Question not found."
422 Unprocessable  — "File type must be Image, PDF, or Video."
```

---

### 8.2 Delete Attachment

**Endpoint:** `DELETE /api/v1/questions/{questionId}/attachments/{attachmentId}`  
**Purpose:** Remove an attachment from a question.  
**Roles & Auth:** Admin, Expert (question author only).  

**Success Response:** `204 No Content`

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
404 Not Found      — "Attachment not found."
```

---

## 9. Exams

---

### 9.1 List Published Exams

**Endpoint:** `GET /api/v1/exams`  
**Purpose:** List all published exams available for purchase.  
**Roles & Auth:** Public (no token required for browsing).  

**Query Parameters:**
```
?country=Qatar
?certificationType=Nursing
?page=1
?pageSize=20
```

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "examId": "uuid",
        "title": "Qatar NCLEX Simulation — Full Exam",
        "description": "180-question simulation matching the Qatar nursing board format.",
        "country": "Qatar",
        "certificationType": "Nursing",
        "durationMinutes": 180,
        "passScore": 70,
        "navigationType": "Free",
        "price": 49.99,
        "currency": "QAR",
        "totalQuestions": 180,
        "isPurchased": false
      }
    ],
    "totalCount": 4,
    "page": 1,
    "pageSize": 20
  }
}
```

**Edge Cases Handled:**
- `isPurchased` field requires auth — if no token, always false
- Only Status = Published exams are returned

**Error States:**
```
500 Internal       — "An unexpected error occurred. Please try again."
```

---

### 9.2 Get Exam Details

**Endpoint:** `GET /api/v1/exams/{examId}`  
**Purpose:** Get full details of a specific exam.  
**Roles & Auth:** Public (browsing); Candidate (purchase status).  

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": {
    "examId": "uuid",
    "title": "Qatar NCLEX Simulation — Full Exam",
    "description": "...",
    "notes": "Please ensure you are in a quiet environment before starting.",
    "durationMinutes": 180,
    "passScore": 70,
    "navigationType": "Free",
    "price": 49.99,
    "currency": "QAR",
    "composition": [
      { "topicName": "General Nursing", "questionCount": 80 },
      { "topicName": "Pediatrics", "questionCount": 40 },
      { "topicName": "Pharmacology", "questionCount": 60 }
    ],
    "isPurchased": true,
    "candidateAttempts": 1
  }
}
```

**Error States:**
```
404 Not Found      — "Exam not found."
403 Forbidden      — "This exam is not currently available."
  (if status = Draft or Archived)
```

---

### 9.3 Create Exam

**Endpoint:** `POST /api/v1/exams`  
**Purpose:** Create a new exam with composition rules.  
**Roles & Auth:** Admin, Expert (verified).  

**Request Body:**
```json
{
  "testBankId": "uuid",
  "title": "Qatar NCLEX Simulation — Full Exam",
  "description": "...",
  "notes": "Please ensure a quiet environment before starting.",
  "durationMinutes": 180,
  "passScore": 70,
  "navigationType": "Free",
  "price": 49.99,
  "currency": "QAR",
  "composition": [
    { "topicId": "uuid", "questionCount": 80 },
    { "topicId": "uuid", "questionCount": 40 },
    { "topicId": "uuid", "questionCount": 60 }
  ]
}
```

**Edge Cases Handled:**
- Each topicId must belong to the specified testBankId
- questionCount per topic cannot exceed the topic's total active questions
- Exam starts as status = Draft
- Exam is not purchasable until Published (see 9.5)
- Action logged to audit_log

**Success Response:** `201 Created` — ExamDto with composition.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only verified experts or admins can create exams."
404 Not Found      — "Test bank not found."
404 Not Found      — "Topic {topicId} not found in this test bank."
409 Conflict       — "Topic {name} has only {n} active questions but {m}
                       were requested in the composition."
422 Unprocessable  — "At least one composition rule is required."
422 Unprocessable  — "Pass score must be between 1 and 100."
422 Unprocessable  — "Duration must be greater than 0 minutes."
```

---

### 9.4 Update Exam

**Endpoint:** `PUT /api/v1/exams/{examId}`  
**Purpose:** Update exam metadata or composition.  
**Roles & Auth:** Admin, Expert (exam creator only).  

**Edge Cases Handled:**
- Cannot update composition if exam has InProgress attempts
- Cannot update if exam is Archived
- Changing price does NOT affect existing payments
- Action logged to audit_log

**Success Response:** `200 OK` — Updated ExamDto.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "You do not have permission to modify this exam."
404 Not Found      — "Exam not found."
409 Conflict       — "Cannot modify composition while candidates have
                       active attempts on this exam."
409 Conflict       — "Archived exams cannot be modified."
```

---

### 9.5 Publish Exam

**Endpoint:** `PUT /api/v1/exams/{examId}/publish`  
**Purpose:** Change exam status from Draft to Published (makes it purchasable).  
**Roles & Auth:** Admin only.  

**Success Response:** `200 OK`
```json
{ "success": true, "data": { "examId": "uuid", "status": "Published" } }
```

**Edge Cases Handled:**
- Validates composition: each topic must have enough questions
- Expert who created it must be is_verified
- Cannot publish an Archived exam
- Action logged to audit_log

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can publish exams."
404 Not Found      — "Exam not found."
409 Conflict       — "Exam is already published."
409 Conflict       — "Cannot publish: topic {name} has only {n} active questions
                       but {m} are required by the composition."
409 Conflict       — "Cannot publish: the creating expert is not verified."
409 Conflict       — "Cannot publish an archived exam."
```

---

### 9.6 Archive Exam

**Endpoint:** `PUT /api/v1/exams/{examId}/archive`  
**Purpose:** Archive an exam (makes it unavailable for new purchases/attempts).  
**Roles & Auth:** Admin only.  

**Success Response:** `200 OK` — `{ "status": "Archived" }`

**Edge Cases Handled:**
- InProgress attempts are NOT terminated — they continue until submitted or abandoned
- No new purchases allowed after archiving
- No new attempts allowed after archiving
- Action logged to audit_log

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can archive exams."
404 Not Found      — "Exam not found."
409 Conflict       — "Exam is already archived."
```

---

### 9.7 Delete Exam

**Endpoint:** `DELETE /api/v1/exams/{examId}`  
**Purpose:** Hard-delete a Draft exam that has never been purchased.  
**Roles & Auth:** Admin only.  

**Success Response:** `204 No Content`

**Edge Cases Handled:**
- Only Draft exams with zero payments can be hard-deleted
- Published or Archived exams must be kept for audit history
- Action logged to audit_log

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can delete exams."
404 Not Found      — "Exam not found."
409 Conflict       — "Only Draft exams with no purchase history can be deleted."
```

---

## 10. Exam Attempts

---

### 10.1 Start Exam Attempt

**Endpoint:** `POST /api/v1/exams/{examId}/start`  
**Purpose:** Begin a new exam attempt for the authenticated candidate.  
**Roles & Auth:** Candidate only.  

**Request:** No body. ExamId from route.

**Success Response:** `201 Created`
```json
{
  "success": true,
  "data": {
    "attemptId": "uuid",
    "examId": "uuid",
    "examTitle": "Qatar NCLEX Simulation",
    "navigationType": "Free",
    "durationMinutes": 180,
    "durationSeconds": 10800,
    "startedAt": "2026-06-03T10:00:00Z",
    "questions": [
      {
        "attemptQuestionId": "uuid",
        "orderIndex": 1,
        "questionBody": "<p>A patient presents with...</p>",
        "attachments": [
          {
            "filePathUrl": "https://cdn.proexam.io/ecg-001.jpg",
            "fileType": "Image",
            "displayOrder": 1,
            "altText": "ECG strip",
            "languageCode": "en"
          }
        ]
      }
    ]
  }
}
```

**Edge Cases Handled:**
- Candidate must have a Completed payment for this exam before starting
- Cannot start if an InProgress attempt for this exam already exists
  (resume instead — see 10.2)
- Cannot start if exam is not Published
- Cannot start if candidate account is Disabled or Suspended
- Questions randomly selected per EXAM_COMPOSITION rules at this moment
- Redis session initialized: exam_session:{attemptId}, exam_timer:{attemptId}
- Correct answers are NOT included in the response (only sent after submission)
- Multiple attempts allowed (each creates a new EXAM_ATTEMPT)

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
404 Not Found      — "Exam not found or is not available."
403 Forbidden      — "You have not purchased this exam."
409 Conflict       — "You already have an active attempt for this exam.
                       Resume your existing attempt instead."
409 Conflict       — "This exam is no longer available for new attempts."
  (Archived exam)
500 Internal       — "Failed to generate exam questions. Please try again."
  (if not enough active questions in topic pool)
```

---

### 10.2 Get Active Attempt (Resume)

**Endpoint:** `GET /api/v1/attempts/{attemptId}`  
**Purpose:** Resume an InProgress exam attempt (e.g., after browser refresh).  
**Roles & Auth:** Candidate (own attempt only).  

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": {
    "attemptId": "uuid",
    "examId": "uuid",
    "navigationType": "Free",
    "remainingSeconds": 8340,
    "status": "InProgress",
    "questions": [
      {
        "attemptQuestionId": "uuid",
        "orderIndex": 1,
        "questionBody": "...",
        "attachments": [],
        "savedAnswer": "Administer oxygen first",
        "isFlagged": false
      }
    ]
  }
}
```

**Edge Cases Handled:**
- savedAnswer populated from Redis first; fallback to PostgreSQL if Redis key expired
- remainingSeconds calculated from started_at + duration - elapsed time
- If attempt is Completed or Abandoned, returns appropriate status
- Candidate cannot access another candidate's attempt

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "You do not have permission to access this attempt."
404 Not Found      — "Attempt not found."
409 Conflict       — "This exam attempt has already been completed."
409 Conflict       — "This exam attempt was abandoned due to timer expiry."
```

---

### 10.3 Autosave Answer

**Endpoint:** `PUT /api/v1/attempts/{attemptId}/questions/{attemptQuestionId}/answer`  
**Purpose:** Save a candidate's answer to a specific question during an active exam.  
**Roles & Auth:** Candidate (own attempt only).  

**Request Body:**
```json
{
  "answerText": "Administer oxygen first"
}
```

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": { "saved": true, "attemptQuestionId": "uuid" }
}
```

**Edge Cases Handled:**
- Saves to Redis immediately (exam_autosave:{attemptId}) → async PostgreSQL write
- Can be called repeatedly for the same question (overwrites previous answer)
- Empty string or null answerText marks question as skipped (clears previous answer)
- Validates that this attemptQuestionId belongs to this attemptId
- Validates that attempt status is still InProgress
- Validates that question index is accessible per navigation type:
  - Linear: can only answer current and previous (never skip ahead)
  - Free: any question in any order

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "You do not have permission to modify this attempt."
404 Not Found      — "Attempt question not found."
409 Conflict       — "This exam attempt is no longer active."
409 Conflict       — "Linear navigation does not allow answering this question yet."
422 Unprocessable  — "Answer text exceeds maximum length."
```

---

### 10.4 Flag / Unflag Question

**Endpoint:** `PUT /api/v1/attempts/{attemptId}/questions/{attemptQuestionId}/flag`  
**Purpose:** Toggle the flagged status of a question during an attempt.  
**Roles & Auth:** Candidate (own attempt only).  

**Request Body:**
```json
{
  "isFlagged": true
}
```

**Success Response:** `200 OK`
```json
{ "success": true, "data": { "attemptQuestionId": "uuid", "isFlagged": true } }
```

**Edge Cases Handled:**
- Idempotent: flagging an already-flagged question returns 200
- Flag state persisted in both Redis and PostgreSQL
- Attempt must be InProgress

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
404 Not Found      — "Attempt question not found."
409 Conflict       — "This exam attempt is no longer active."
```

---

### 10.5 Submit Exam Attempt

**Endpoint:** `POST /api/v1/attempts/{attemptId}/submit`  
**Purpose:** Submit a completed exam attempt and trigger report generation.  
**Roles & Auth:** Candidate (own attempt only).  

**Request Body:**
```json
{
  "finalAnswers": [
    { "attemptQuestionId": "uuid", "answerText": "Administer oxygen first" }
  ]
}
```

**Success Response:** `202 Accepted`
```json
{
  "success": true,
  "data": {
    "attemptId": "uuid",
    "status": "Completed",
    "score": 78,
    "passed": true,
    "totalTimeSeconds": 5847,
    "reportStatus": "generating",
    "reportUrl": "/api/v1/reports/uuid",
    "message": "Your exam has been submitted. Your detailed report will be ready shortly."
  }
}
```

**Edge Cases Handled:**
- Final sync: any answers in finalAnswers body override Redis/PostgreSQL state
  (handles last-moment answers that weren't autosaved)
- Redis keys deleted after final sync
- EXAM_ATTEMPT status set to Completed inside a transaction
- Background job enqueued inside same transaction (Hangfire)
- Score calculated immediately on submit (sum of is_correct / total × 100)
- passed determined by score >= exam.pass_score
- 202 Accepted (not 200) because report is not yet ready
- Duplicate submission (submit twice): second call returns 409

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "You do not have permission to submit this attempt."
404 Not Found      — "Attempt not found."
409 Conflict       — "This exam attempt has already been submitted."
409 Conflict       — "This exam attempt was abandoned. It cannot be submitted."
422 Unprocessable  — "Invalid attempt question ID in finalAnswers."
```

---

### 10.6 Abandon Exam (System-initiated)

**Endpoint:** `POST /api/v1/attempts/{attemptId}/abandon`  
**Purpose:** Mark an attempt as Abandoned (called by background job when timer expires,
or by admin).  
**Roles & Auth:** Admin only (system also triggers via Hangfire job).  

**Success Response:** `200 OK` — `{ "status": "Abandoned" }`

**Edge Cases Handled:**
- Redis session keys cleaned up on abandon
- Partial score is NOT recorded (score = null, passed = null)
- Attempt is permanently closed — cannot be restarted

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
404 Not Found      — "Attempt not found."
409 Conflict       — "Only InProgress attempts can be abandoned."
```

---

### 10.7 List All Attempts for an Exam (Admin/Expert)

**Endpoint:** `GET /api/v1/exams/{examId}/attempts`  
**Purpose:** View all candidate attempts on a specific exam.  
**Roles & Auth:** Admin, Expert.  

**Query Parameters:**
```
?status=Completed
?page=1
?pageSize=20
```

**Success Response:** `200 OK` — Paginated list of attempt summaries.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
404 Not Found      — "Exam not found."
```

---

## 11. Reports

---

### 11.1 Get Exam Report

**Endpoint:** `GET /api/v1/reports/{attemptId}`  
**Purpose:** Retrieve the diagnostic report for a completed exam attempt.  
**Roles & Auth:** Candidate (own report only), Admin, Expert.  

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": {
    "reportId": "uuid",
    "attemptId": "uuid",
    "examTitle": "Qatar NCLEX Simulation",
    "score": 78,
    "passed": true,
    "passScore": 70,
    "totalTimeSeconds": 5847,
    "completedAt": "2026-06-03T12:37:00Z",
    "topicBreakdowns": [
      {
        "topicName": "General Nursing",
        "correctCount": 64,
        "incorrectCount": 16,
        "scorePercent": 80.0,
        "timeSpentSeconds": 2400
      },
      {
        "topicName": "Pediatrics",
        "correctCount": 24,
        "incorrectCount": 16,
        "scorePercent": 60.0,
        "timeSpentSeconds": 1800
      }
    ],
    "flaggedQuestions": [
      {
        "orderIndex": 12,
        "questionBody": "<p>A 4-year-old presents with...</p>",
        "yourAnswer": "Option B",
        "correctAnswer": "Option A",
        "explanation": "..."
      }
    ],
    "recommendations": [
      "Focus on Pediatrics — your score of 60% is below the passing threshold for this topic.",
      "Review pharmacology content in the Pediatrics section.",
      "You spent an average of 45 seconds on Pharmacology questions — consider time management practice."
    ],
    "generatedAt": "2026-06-03T12:38:45Z"
  }
}
```

**Edge Cases Handled:**
- If report is still being generated (status = Completed but no EXAM_REPORT yet):
  returns 202 Accepted with `{ "reportStatus": "generating" }`
- Candidate can only access their own reports
- Experts and Admins can access any report
- Correct answers revealed only in the report (never during the exam)

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "You do not have permission to view this report."
404 Not Found      — "Report not found. Ensure the attempt is completed."
202 Accepted       — "Your report is still being generated. Please check back shortly."
  Body: { "reportStatus": "generating", "estimatedWaitSeconds": 30 }
```

---

## 12. Payments

---

### 12.1 Initiate Payment

**Endpoint:** `POST /api/v1/payments/initiate`  
**Purpose:** Initiate a payment for an exam, optionally applying a coupon.  
**Roles & Auth:** Candidate only.  
**Rate Limit:** 3 requests/minute per candidate.  

**Request Body:**
```json
{
  "examId": "uuid",
  "couponCode": "NURSE20",
  "currency": "QAR"
}
```

**Success Response:** `201 Created`
```json
{
  "success": true,
  "data": {
    "paymentId": "uuid",
    "examId": "uuid",
    "examTitle": "Qatar NCLEX Simulation",
    "originalAmount": 49.99,
    "discountApplied": 10.00,
    "finalAmount": 39.99,
    "currency": "QAR",
    "couponCode": "NURSE20",
    "checkoutUrl": "https://eu-test.oppwa.com/v1/paymentWidgets.js?checkoutId=...",
    "hyperpayCheckoutId": "...",
    "paymentStatus": "Pending"
  }
}
```

**Edge Cases Handled:**
- Coupon validation at request time:
  - Coupon code case-insensitively matched
  - Coupon not expired (expires_at > now)
  - Coupon not exhausted (current_usage_count < max_total_uses)
  - Candidate hasn't exceeded max_uses_per_candidate
  - Coupon applicability matches (Exam, TestBank, or SiteWide)
  - If coupon is for a TestBank, exam must belong to that TestBank
  - If coupon is for a specific Exam, examId must match
- Candidate already purchased this exam: allow re-purchase (no block)
  (candidates can buy multiple attempts)
- Exam must be Published
- Payment record created with status = Pending
- Coupon is NOT incremented at this stage (only on webhook confirmation)

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only candidates can make payments."
404 Not Found      — "Exam not found or is not available for purchase."
404 Not Found      — "Coupon code not found."
409 Conflict       — "This coupon has expired."
409 Conflict       — "This coupon has reached its maximum number of uses."
409 Conflict       — "You have already used this coupon the maximum number of times."
409 Conflict       — "This coupon is not applicable to this exam."
422 Unprocessable  — "Currency is required."
429 Too Many Req   — "Too many payment attempts. Please try again in a moment."
500 Internal       — "Payment gateway is currently unavailable. Please try again."
```

---

### 12.2 HyperPay Webhook

**Endpoint:** `POST /api/v1/payments/webhook`  
**Purpose:** Receive payment confirmation from HyperPay.  
**Roles & Auth:** Public (verified via HMAC signature — see security rules).  

**Request Headers:**
```
X-HyperPay-Signature: HMAC-SHA256-hex-signature
Content-Type: application/json
```

**Request Body (HyperPay format):**
```json
{
  "id": "hyperpay-transaction-id",
  "result": { "code": "000.100.110", "description": "Request successfully processed" },
  "paymentType": "DB",
  "merchantTransactionId": "proexam-payment-uuid"
}
```

**Success Response:** `200 OK`
```json
{ "received": true }
```

**Edge Cases Handled:**

SECURITY — Step 1 (before any DB operations):
  - Extract X-HyperPay-Signature header
  - Compute HMAC-SHA256 of raw request body using shared secret
  - Compare using constant-time string comparison (CryptographicOperations.FixedTimeEquals)
  - Reject 401 if mismatch

IDEMPOTENCY:
  - If payment already has status = Completed and same hyperpay_id → return 200 (idempotent)
  - If payment not found by merchantTransactionId → return 200 (log and ignore;
    do not expose 404 to external callers)

DELAYED WEBHOOK (webhook arrives after candidate already started exam):
  - Update payment status to Completed
  - Exam access already granted? No action needed (exam_attempt exists and is valid)
  - Log to audit_log for traceability

FAILED PAYMENT WEBHOOK:
  - Update payment status to Failed
  - Do NOT decrement coupon usage count (was never incremented)
  - Send failure notification to candidate

SUCCESS FLOW:
  - Update payment status = Completed
  - Atomically increment coupon.current_usage_count (if coupon was used)
  - Send payment confirmation notification to candidate

**Error States:**
```
401 Unauthorized   — Returned only for HMAC signature failure
  Body: { "error": "Invalid webhook signature" }
200 OK             — Returned for ALL other cases (even errors) to prevent
                     HyperPay retry storms. All errors logged internally.
```

---

### 12.3 Get My Payment History

**Endpoint:** `GET /api/v1/payments/me`  
**Purpose:** List all payments made by the authenticated candidate.  
**Roles & Auth:** Candidate only.  

**Success Response:** `200 OK` — Paginated list of PaymentDto.
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "paymentId": "uuid",
        "examTitle": "Qatar NCLEX Simulation",
        "amount": 39.99,
        "discountApplied": 10.00,
        "currency": "QAR",
        "status": "Completed",
        "couponCode": "NURSE20",
        "paidAt": "2026-06-01T09:30:00Z"
      }
    ],
    "totalCount": 2
  }
}
```

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
```

---

### 12.4 Get All Payments (Admin)

**Endpoint:** `GET /api/v1/admin/payments`  
**Purpose:** View all system payments.  
**Roles & Auth:** Admin only.  

**Query Parameters:**
```
?status=Completed
?candidateId=uuid
?examId=uuid
?from=2026-01-01
?to=2026-06-03
?page=1
?pageSize=20
```

**Success Response:** `200 OK` — Paginated list of PaymentDto.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can view all payments."
```

---

## 13. Coupons

---

### 13.1 List Coupons

**Endpoint:** `GET /api/v1/coupons`  
**Purpose:** List all coupons with usage statistics.  
**Roles & Auth:** Admin only.  

**Query Parameters:**
```
?isExpired=false
?targetType=Exam
?page=1
?pageSize=20
```

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "couponId": "uuid",
        "code": "NURSE20",
        "description": "20% off for nursing students",
        "discountType": "Percentage",
        "discountValue": 20.0,
        "maxTotalUses": 100,
        "maxUsesPerCandidate": 1,
        "currentUsageCount": 47,
        "remainingUses": 53,
        "expiresAt": "2026-12-31T23:59:59Z",
        "isExpired": false,
        "isExhausted": false,
        "applicability": [
          { "targetType": "TestBank", "targetId": "uuid", "targetName": "Qatar NCLEX Bank" }
        ],
        "createdAt": "2026-01-01T00:00:00Z"
      }
    ]
  }
}
```

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can manage coupons."
```

---

### 13.2 Get Coupon by ID

**Endpoint:** `GET /api/v1/coupons/{couponId}`  
**Purpose:** Get details of a specific coupon.  
**Roles & Auth:** Admin only.  

**Success Response:** `200 OK` — Full CouponDto (same structure as list item).

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can manage coupons."
404 Not Found      — "Coupon not found."
```

---

### 13.3 Validate Coupon (Candidate-facing)

**Endpoint:** `POST /api/v1/coupons/validate`  
**Purpose:** Validate a coupon code against a specific exam before payment.  
**Roles & Auth:** Candidate only.  

**Request Body:**
```json
{
  "couponCode": "NURSE20",
  "examId": "uuid"
}
```

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": {
    "isValid": true,
    "couponCode": "NURSE20",
    "discountType": "Percentage",
    "discountValue": 20.0,
    "originalPrice": 49.99,
    "discountAmount": 10.00,
    "finalPrice": 39.99,
    "currency": "QAR"
  }
}
```

**Edge Cases Handled:**
- Does NOT increment usage count (validation only)
- Checks all rules: expiry, total uses, per-candidate uses, applicability
- Coupon code matched case-insensitively

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
200 OK with isValid: false — returned for all invalid states (no 4xx):
  { "isValid": false, "reason": "This coupon has expired." }
  { "isValid": false, "reason": "This coupon is not valid for this exam." }
  { "isValid": false, "reason": "This coupon has reached its usage limit." }
  { "isValid": false, "reason": "You have already used this coupon." }
```

---

### 13.4 Create Coupon

**Endpoint:** `POST /api/v1/coupons`  
**Purpose:** Create a new discount coupon.  
**Roles & Auth:** Admin only.  

**Request Body:**
```json
{
  "code": "NURSE20",
  "description": "20% off for nursing students",
  "discountType": "Percentage",
  "discountValue": 20.0,
  "maxTotalUses": 100,
  "maxUsesPerCandidate": 1,
  "expiresAt": "2026-12-31T23:59:59Z",
  "applicability": [
    { "targetType": "TestBank", "targetId": "uuid" }
  ]
}
```

**Validation Rules:**
- code: 6–10 chars, alphanumeric only, case-insensitively unique
- discountType Percentage: discountValue 1–100
- discountType FixedAmount: discountValue > 0
- maxTotalUses: ≥ 1
- maxUsesPerCandidate: ≥ 1, ≤ maxTotalUses
- expiresAt: must be in the future
- applicability: if targetType is Exam or TestBank, targetId must reference
  a real exam/test bank

**Success Response:** `201 Created` — CouponDto.

**Edge Cases Handled:**
- SiteWide applicability: targetId must be null
- Multiple applicability rows allowed (e.g., applicable to 3 specific exams)
- Action logged to audit_log

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can create coupons."
409 Conflict       — "A coupon with code '{code}' already exists."
404 Not Found      — "Target exam/test bank not found for applicability rule."
422 Unprocessable  — "Percentage discount must be between 1 and 100."
422 Unprocessable  — "Expiry date must be in the future."
422 Unprocessable  — "Code must be 6–10 alphanumeric characters."
422 Unprocessable  — "SiteWide applicability rules must not specify a target ID."
```

---

### 13.5 Update Coupon

**Endpoint:** `PUT /api/v1/coupons/{couponId}`  
**Purpose:** Update coupon details.  
**Roles & Auth:** Admin only.  

**Edge Cases Handled:**
- Cannot change coupon code (immutable once created)
- Cannot reduce maxTotalUses below currentUsageCount
- Cannot set expiresAt to past date if coupon has been used
- Replacing applicability: old applicability rows deleted, new ones inserted
- Action logged to audit_log

**Success Response:** `200 OK` — Updated CouponDto.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can modify coupons."
404 Not Found      — "Coupon not found."
409 Conflict       — "Cannot reduce max uses below current usage count ({n})."
422 Unprocessable  — "Coupon code cannot be changed after creation."
```

---

### 13.6 Delete Coupon

**Endpoint:** `DELETE /api/v1/coupons/{couponId}`  
**Purpose:** Delete a coupon.  
**Roles & Auth:** Admin only.  

**Success Response:** `204 No Content`

**Edge Cases Handled:**
- Cannot delete if coupon has been used (currentUsageCount > 0)
  (audit trail — payment records still reference it)
- Expired coupons CAN be deleted
- Action logged to audit_log

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can delete coupons."
404 Not Found      — "Coupon not found."
409 Conflict       — "Cannot delete a coupon that has been used.
                       Deactivate it by setting its expiry to the past instead."
```

---

## 14. Notifications

---

### 14.1 Get My Notifications

**Endpoint:** `GET /api/v1/notifications`  
**Purpose:** Retrieve notifications for the authenticated user.  
**Roles & Auth:** Any authenticated user.  

**Query Parameters:**
```
?isRead=false    (filter unread only)
?page=1
?pageSize=20
```

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "notificationId": "uuid",
        "type": "Result",
        "message": "Your Qatar NCLEX Simulation report is ready. You scored 78%.",
        "isRead": false,
        "sentAt": "2026-06-03T12:38:45Z",
        "readAt": null
      }
    ],
    "unreadCount": 3,
    "totalCount": 12
  }
}
```

**Error States:**
```
401 Unauthorized   — "Authentication required."
```

---

### 14.2 Mark Notification as Read

**Endpoint:** `PUT /api/v1/notifications/{notificationId}/read`  
**Purpose:** Mark a specific notification as read.  
**Roles & Auth:** Any authenticated user (own notifications only).  

**Success Response:** `200 OK`
```json
{ "success": true, "data": { "notificationId": "uuid", "isRead": true, "readAt": "..." } }
```

**Edge Cases Handled:**
- Idempotent: marking an already-read notification returns 200
- Updates read_at timestamp only on first read

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "You do not have permission to modify this notification."
404 Not Found      — "Notification not found."
```

---

### 14.3 Mark All Notifications as Read

**Endpoint:** `PUT /api/v1/notifications/read-all`  
**Purpose:** Mark all unread notifications for the authenticated user as read.  
**Roles & Auth:** Any authenticated user.  

**Success Response:** `200 OK`
```json
{ "success": true, "data": { "markedCount": 5 } }
```

**Error States:**
```
401 Unauthorized   — "Authentication required."
```

---

### 14.4 Send Notification (Admin)

**Endpoint:** `POST /api/v1/notifications/send`  
**Purpose:** Admin sends a manual notification to a user or group.  
**Roles & Auth:** Admin only.  

**Request Body:**
```json
{
  "targetType": "User",
  "targetId": "uuid",
  "type": "Marketing",
  "message": "New UAE nursing exam now available! Use code UAE10 for 10% off."
}
```

**Edge Cases Handled:**
- targetType = "All" sends to all Candidates (bulk notification)
- targetType = "User" sends to specific user
- Action logged to audit_log

**Success Response:** `201 Created`
```json
{ "success": true, "data": { "sentCount": 1 } }
```

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can send manual notifications."
404 Not Found      — "Target user not found."
422 Unprocessable  — "Message is required."
```

---

## 15. Admin — User Management

---

### 15.1 List All Users

**Endpoint:** `GET /api/v1/admin/users`  
**Purpose:** List all users in the system.  
**Roles & Auth:** Admin only.  

**Query Parameters:**
```
?role=Candidate
?accountStatus=Active
?search=sarah@
?page=1
?pageSize=20
```

**Success Response:** `200 OK` — Paginated list of UserManagementDto.
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "userId": "uuid",
        "email": "sarah@example.com",
        "firstName": "Sarah",
        "lastName": "Ahmed",
        "role": "Candidate",
        "accountStatus": "Active",
        "lastLogin": "2026-06-01T08:00:00Z",
        "createdAt": "2026-01-01T00:00:00Z"
      }
    ],
    "totalCount": 1540
  }
}
```

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can manage users."
```

---

### 15.2 Get User by ID

**Endpoint:** `GET /api/v1/admin/users/{userId}`  
**Purpose:** Get full user profile including role-specific data.  
**Roles & Auth:** Admin only.  

**Success Response:** `200 OK` — Full UserManagementDto.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can manage users."
404 Not Found      — "User not found."
```

---

### 15.3 Update User Account Status

**Endpoint:** `PUT /api/v1/admin/users/{userId}/status`  
**Purpose:** Activate, disable, or suspend a user account.  
**Roles & Auth:** Admin only.  

**Request Body:**
```json
{
  "accountStatus": "Suspended",
  "reason": "Suspicious activity detected — multiple concurrent logins."
}
```

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": { "userId": "uuid", "accountStatus": "Suspended" }
}
```

**Edge Cases Handled:**
- Admin cannot disable their own account
- If user has InProgress exam attempts and is Disabled: attempts continue
  until submitted or timer expires (not forcefully terminated)
- If user is Disabled/Suspended and has active refresh tokens:
  tokens are invalidated immediately
- Action logged to audit_log with reason

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can change account status."
403 Forbidden      — "Administrators cannot disable their own account."
404 Not Found      — "User not found."
422 Unprocessable  — "Invalid account status value."
```

---

### 15.4 Get User Exam History (Admin View)

**Endpoint:** `GET /api/v1/admin/users/{userId}/attempts`  
**Purpose:** View all exam attempts for a specific user.  
**Roles & Auth:** Admin only.  

**Success Response:** `200 OK` — Paginated list of attempt summaries.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can view user attempt history."
404 Not Found      — "User not found."
```

---

## 16. Admin — Audit Logs

---

### 16.1 List Audit Logs

**Endpoint:** `GET /api/v1/admin/audit-logs`  
**Purpose:** View append-only system audit trail.  
**Roles & Auth:** Admin only.  

**Query Parameters:**
```
?userId=uuid            (filter by actor)
?entityType=coupon      (filter by entity)
?entityId=uuid          (filter by specific record)
?actionType=Update
?from=2026-01-01T00:00:00Z
?to=2026-06-03T23:59:59Z
?page=1
?pageSize=50
```

**Success Response:** `200 OK`
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "logId": "uuid",
        "userId": "uuid",
        "userEmail": "admin@proexam.io",
        "actionType": "Update",
        "entityType": "coupon",
        "entityId": "uuid",
        "oldValues": { "discountValue": 15.0 },
        "newValues": { "discountValue": 20.0 },
        "ipAddress": "192.168.1.1",
        "createdAt": "2026-06-02T14:30:00Z"
      }
    ],
    "totalCount": 8742
  }
}
```

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only administrators can access audit logs."
```

---

### 16.2 Get Audit Log Entry

**Endpoint:** `GET /api/v1/admin/audit-logs/{logId}`  
**Purpose:** Get a single audit log entry with full old/new values.  
**Roles & Auth:** Admin only.  

**Success Response:** `200 OK` — Full AuditLogDto.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
404 Not Found      — "Audit log entry not found."
```

---

## 17. Expert — Feedback

---

### 17.1 Submit Feedback on Question

**Endpoint:** `POST /api/v1/questions/{questionId}/feedback`  
**Purpose:** Expert leaves quality-control feedback on a question.  
**Roles & Auth:** Expert only.  

**Request Body:**
```json
{
  "comment": "The stem of this question is ambiguous — 'administer' could mean oral or IV. Please clarify the route in the question body."
}
```

**Success Response:** `201 Created`
```json
{
  "success": true,
  "data": {
    "feedbackId": "uuid",
    "questionId": "uuid",
    "comment": "...",
    "createdAt": "2026-06-03T10:00:00Z"
  }
}
```

**Edge Cases Handled:**
- Expert can leave multiple feedbacks on the same question
- Feedback on a soft-deleted question is allowed (for historical review)

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Only experts can submit feedback."
404 Not Found      — "Question not found."
422 Unprocessable  — "Feedback comment is required."
```

---

### 17.2 List Feedback for Question

**Endpoint:** `GET /api/v1/questions/{questionId}/feedback`  
**Purpose:** View all feedback submitted for a question.  
**Roles & Auth:** Admin, Expert.  

**Success Response:** `200 OK` — List of FeedbackDto with expert names.

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "Access denied."
404 Not Found      — "Question not found."
```

---

### 17.3 Delete Feedback

**Endpoint:** `DELETE /api/v1/questions/{questionId}/feedback/{feedbackId}`  
**Purpose:** Remove a feedback entry.  
**Roles & Auth:** Admin, Expert (own feedback only).  

**Success Response:** `204 No Content`

**Error States:**
```
401 Unauthorized   — "Authentication required."
403 Forbidden      — "You can only delete your own feedback."
404 Not Found      — "Feedback not found."
```

---

## Appendix A — Complete Endpoint Index

| Method | Route                                                     | Roles          |
|--------|-----------------------------------------------------------|----------------|
| GET    | /health                                                   | Public         |
| POST   | /api/v1/auth/register                                     | Public         |
| POST   | /api/v1/auth/login                                        | Public         |
| POST   | /api/v1/auth/refresh                                      | Public         |
| POST   | /api/v1/auth/logout                                       | Authenticated  |
| POST   | /api/v1/auth/register-expert                              | Admin          |
| GET    | /api/v1/candidates/me                                     | Candidate      |
| PUT    | /api/v1/candidates/me                                     | Candidate      |
| GET    | /api/v1/candidates/me/attempts                            | Candidate      |
| GET    | /api/v1/experts                                           | Admin          |
| GET    | /api/v1/experts/{expertId}                                | Admin          |
| PUT    | /api/v1/experts/{expertId}/verify                         | Admin          |
| GET    | /api/v1/experts/me                                        | Expert         |
| GET    | /api/v1/test-banks                                        | Admin, Expert  |
| GET    | /api/v1/test-banks/{testBankId}                           | Admin, Expert  |
| POST   | /api/v1/test-banks                                        | Admin, Expert  |
| PUT    | /api/v1/test-banks/{testBankId}                           | Admin, Expert  |
| DELETE | /api/v1/test-banks/{testBankId}                           | Admin          |
| GET    | /api/v1/test-banks/{testBankId}/topics                    | Admin, Expert  |
| POST   | /api/v1/test-banks/{testBankId}/topics                    | Admin, Expert  |
| PUT    | /api/v1/test-banks/{testBankId}/topics/{topicId}          | Admin, Expert  |
| DELETE | /api/v1/test-banks/{testBankId}/topics/{topicId}          | Admin          |
| GET    | /api/v1/topics/{topicId}/questions                        | Admin, Expert  |
| GET    | /api/v1/questions/{questionId}                            | Admin, Expert  |
| POST   | /api/v1/topics/{topicId}/questions                        | Admin, Expert  |
| PUT    | /api/v1/questions/{questionId}                            | Admin, Expert  |
| DELETE | /api/v1/questions/{questionId}                            | Admin          |
| POST   | /api/v1/questions/{questionId}/attachments                | Admin, Expert  |
| DELETE | /api/v1/questions/{questionId}/attachments/{attachmentId} | Admin, Expert  |
| GET    | /api/v1/exams                                             | Public         |
| GET    | /api/v1/exams/{examId}                                    | Public         |
| POST   | /api/v1/exams                                             | Admin, Expert  |
| PUT    | /api/v1/exams/{examId}                                    | Admin, Expert  |
| PUT    | /api/v1/exams/{examId}/publish                            | Admin          |
| PUT    | /api/v1/exams/{examId}/archive                            | Admin          |
| DELETE | /api/v1/exams/{examId}                                    | Admin          |
| GET    | /api/v1/exams/{examId}/attempts                           | Admin, Expert  |
| POST   | /api/v1/exams/{examId}/start                              | Candidate      |
| GET    | /api/v1/attempts/{attemptId}                              | Candidate      |
| PUT    | /api/v1/attempts/{attemptId}/questions/{aqId}/answer      | Candidate      |
| PUT    | /api/v1/attempts/{attemptId}/questions/{aqId}/flag        | Candidate      |
| POST   | /api/v1/attempts/{attemptId}/submit                       | Candidate      |
| POST   | /api/v1/attempts/{attemptId}/abandon                      | Admin          |
| GET    | /api/v1/reports/{attemptId}                               | Candidate, Admin, Expert |
| POST   | /api/v1/payments/initiate                                 | Candidate      |
| POST   | /api/v1/payments/webhook                                  | Public (HMAC)  |
| GET    | /api/v1/payments/me                                       | Candidate      |
| GET    | /api/v1/admin/payments                                    | Admin          |
| GET    | /api/v1/coupons                                           | Admin          |
| GET    | /api/v1/coupons/{couponId}                                | Admin          |
| POST   | /api/v1/coupons/validate                                  | Candidate      |
| POST   | /api/v1/coupons                                           | Admin          |
| PUT    | /api/v1/coupons/{couponId}                                | Admin          |
| DELETE | /api/v1/coupons/{couponId}                                | Admin          |
| GET    | /api/v1/notifications                                     | Authenticated  |
| PUT    | /api/v1/notifications/{notificationId}/read               | Authenticated  |
| PUT    | /api/v1/notifications/read-all                            | Authenticated  |
| POST   | /api/v1/notifications/send                                | Admin          |
| GET    | /api/v1/admin/users                                       | Admin          |
| GET    | /api/v1/admin/users/{userId}                              | Admin          |
| PUT    | /api/v1/admin/users/{userId}/status                       | Admin          |
| GET    | /api/v1/admin/users/{userId}/attempts                     | Admin          |
| GET    | /api/v1/admin/audit-logs                                  | Admin          |
| GET    | /api/v1/admin/audit-logs/{logId}                          | Admin          |
| POST   | /api/v1/questions/{questionId}/feedback                   | Expert         |
| GET    | /api/v1/questions/{questionId}/feedback                   | Admin, Expert  |
| DELETE | /api/v1/questions/{questionId}/feedback/{feedbackId}      | Admin, Expert  |

**Total Endpoints: 64**

---

## Appendix B — Middleware Stack (Phase 4 Priority Order)

1. `X-Correlation-ID` middleware (generates UUID per request, attaches to response)
2. Rate Limiting middleware (ASP.NET Core built-in)
3. JWT Authentication middleware
4. Global Exception Handler (ProblemDetails)
5. Request Logging middleware
6. CORS middleware (Angular origin only)

---

*API Design Specification v1.0 | ProExam Simulator | 2026-06-03*  
*Reviewed by Agent Council: Architect · DBA · Security Expert*  
*Status: Approved for Phase 4 Implementation*
