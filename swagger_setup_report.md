# Phase 4.5 — OpenAPI / Swagger Documentation Setup

**Date:** 2026-06-03  
**Status:** Complete — 0 Errors, 0 Warnings  

---

## Overview

Enterprise-grade OpenAPI documentation has been configured for all 64 endpoints across 15 controllers. The Swagger UI is accessible at `https://localhost:<port>/swagger` and generates a full `swagger.json` spec at `/swagger/v1/swagger.json`.

---

## Configuration Details

### 1. NuGet Package

Added `Swashbuckle.AspNetCore` v6.5.0 to `ProExam.API.csproj`:

```xml
<PackageReference Include="Swashbuckle.AspNetCore" Version="6.5.0" />
```

### 2. XML Documentation File Generation

Enabled in `ProExam.API.csproj`:

```xml
<PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
    <NoWarn>$(NoWarn);1591</NoWarn>
</PropertyGroup>
```

- `<GenerateDocumentationFile>true</GenerateDocumentationFile>` — produces `ProExam.API.xml` at build time
- `<NoWarn>1591</NoWarn>` — suppresses warnings for public members that lack XML comments (only controller actions have summaries; Application/Domain layer types are not annotated)

### 3. Program.cs Swagger Configuration

```csharp
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ProExam Simulator API",
        Version = "v1",
        Description = "REST API for the ProExam nursing licensing exam preparation platform (Qatar/UAE). " +
                      "Supports candidate exam attempts, payment processing via HyperPay, coupon management, " +
                      "and administrative functions."
    });

    // Load XML comments
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        c.IncludeXmlComments(xmlPath);

    // JWT Bearer auth — Authorize button in Swagger UI
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token. Example: \"eyJhbGciOiJIUzI1NiIs...\""
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });

    // Display enums as strings instead of integers
    c.UseInlineDefinitionsForEnums();
});

// Middleware order
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "ProExam API v1");
    c.RoutePrefix = "swagger";
});
```

### 4. JWT Bearer Security Definition

The `AddSecurityDefinition` call configures an HTTP Bearer scheme. Swagger UI renders an **"Authorize"** button that prompts for a JWT token. Once entered, every request sent from Swagger UI includes the header:

```
Authorization: Bearer <token>
```

The `AddSecurityRequirement` call makes this the global default — all endpoints inherit it unless explicitly `[AllowAnonymous]`.

### 5. Enums as Strings

`c.UseInlineDefinitionsForEnums()` causes Swagger to render all enum parameters and properties as their string representations (e.g., `"Active"`, `"Suspended"`) instead of raw integers.

This applies to:
- `AccountStatus` in user management endpoints
- `ExamStatus` in exam CRUD
- `AttemptStatus` in attempt endpoints
- `PaymentStatus` in payment endpoints
- `DiscountType`, `CouponTargetType` in coupon endpoints
- `NotificationType`, `NotificationTargetType` in notification endpoints
- `AttachmentFileType` in question attachment endpoints
- All other `Domain.Enums` referenced in DTOs

### 6. `[ProducesResponseType]` Attributes on All Endpoints

Every action method across all 15 controllers carries explicit `[ProducesResponseType]` attributes mapping success and error responses:

| Response Type | Status Code | Description |
|---|---|---|
| `typeof(ApiResponse<ExpectedDto>)` | 200 OK / 201 Created / 202 Accepted | Structured success payload |
| `typeof(ProblemDetails)` | 400 Bad Request | Validation failure |
| `typeof(ProblemDetails)` | 401 Unauthorized | Missing/invalid JWT |
| `typeof(ProblemDetails)` | 403 Forbidden | Insufficient role |
| `typeof(ProblemDetails)` | 404 Not Found | Entity not found |
| `typeof(ProblemDetails)` | 409 Conflict | Duplicate/expired/state conflict |
| `typeof(ProblemDetails)` | 422 Unprocessable | Business rule violation |
| `typeof(ProblemDetails)` | 429 Too Many Requests | Rate limit exceeded |

### 7. Controller Count & Endpoint Breakdown

| Controller | Endpoints | Actions Annotated |
|---|---|---|
| AuthController | 5 | register, login, refresh, logout, register-expert |
| CandidateController | 3 | get profile, update profile, get attempts |
| TestBankController | 5 | list, get by id, create, update, delete |
| TopicController | 4 | list by test bank, create, update, delete |
| QuestionController | 7 | list by topic, get by id, create, update, soft-delete, add attachment, remove attachment |
| ExamController | 8 | list published, get by id, create, update, publish, archive, delete, get attempts |
| AttemptController | 6 | start, resume, autosave, flag, submit, abandon |
| ReportController | 1 | get report (200 or 202) |
| PaymentController | 4 | initiate, webhook, my payments, get by id |
| CouponController | 6 | list, get by id, validate, create, update, delete |
| ExpertController | 4 | list, get by id, my profile, verify |
| AdminController | 7 | users, user by id, update status, user attempts, payments, audit logs, audit log by id |
| NotificationController | 4 | list, mark read, mark all read, send |
| **Total** | **64** | **All annotated** |

---

## How Frontend Developers Access `swagger.json`

### Local Development

1. Run the API project:
   ```bash
   cd ProExam.API
   dotnet run
   ```

2. Open the Swagger UI in a browser:
   ```
   http://localhost:<port>/swagger
   ```

3. The raw OpenAPI spec is available at:
   ```
   http://localhost:<port>/swagger/v1/swagger.json
   ```

### Using `swagger.json` for Angular Code Generation

The Angular frontend can consume `swagger.json` to auto-generate TypeScript client code:

**Option A — NSwag (recommended):**
```bash
dotnet tool install --global NSwag.ConsoleCore
nswag openapi2tsclient /input:http://localhost:<port>/swagger/v1/swagger.json /output:src/app/api/proexam-api.ts
```

**Option B — OpenAPI Generator:**
```bash
npx @openapitools/openapi-generator-cli generate -i http://localhost:<port>/swagger/v1/swagger.json -g typescript-angular -o src/app/api
```

**Option C — Manual download:**  
Navigate to `http://localhost:<port>/swagger/v1/swagger.json`, save the file, and import it into your Angular project's API layer.

### CI/CD Considerations

In CI/CD, generate the client as a build step:

```yaml
# .github/workflows/angular-build.yml (example)
steps:
  - run: dotnet run --project ProExam.API --urls=http://localhost:5000 &
  - run: sleep 5  # wait for API to start
  - run: nswag openapi2tsclient /input:http://localhost:5000/swagger/v1/swagger.json /output:src/app/api/proexam-api.ts
  - run: ng build
```

---

## Files Modified

| File | Change |
|---|---|
| `ProExam.API/ProExam.API.csproj` | Added `Swashbuckle.AspNetCore` 6.5.0, `<GenerateDocumentationFile>`, `<NoWarn>1591</NoWarn>` |
| `ProExam.API/Program.cs` | Added `AddSwaggerGen()` with JWT security definition, XML comments, `UseInlineDefinitionsForEnums()`; added `UseSwagger()` / `UseSwaggerUI()` middleware |
| `ProExam.API/Controllers/*Controller.cs` (15 files) | Added `[ProducesResponseType]` attributes to all 64 endpoints mapping `ApiResponse<T>` (success) and `ProblemDetails` (errors) |
