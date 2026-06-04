# Phase 4 — Batch 4 Report: Payments, Coupons, Experts, Admin, Notifications

**Date:** 2026-06-03  
**Status:** Complete — 0 Errors, 0 Warnings  
**Build Target:** net8.0  

---

## Summary

Batch 4 completes Phase 4 by adding the final 5 controllers (15 total) and their supporting service layer components. All endpoints are wired with JWT role checks, `ApiResponse<T>` envelope, pagination, and `ApiException` → `ProblemDetails` error handling.

---

## New Controllers & Endpoints

| Controller | Endpoint | Method | Route | Authorization |
|---|---|---|---|---|
| PaymentController | Initiate Payment | `POST` | `/api/v1/payments/initiate` | Candidate |
| PaymentController | HyperPay Webhook | `POST` | `/api/v1/payments/webhook` | Public (HMAC) |
| PaymentController | My Payment History | `GET` | `/api/v1/payments/me` | Candidate |
| PaymentController | Payment by ID | `GET` | `/api/v1/payments/{paymentId}` | Candidate |
| CouponController | List Coupons | `GET` | `/api/v1/coupons` | Admin |
| CouponController | Get Coupon by ID | `GET` | `/api/v1/coupons/{couponId}` | Admin |
| CouponController | Validate Coupon | `POST` | `/api/v1/coupons/validate` | Candidate |
| CouponController | Create Coupon | `POST` | `/api/v1/coupons` | Admin |
| CouponController | Update Coupon | `PUT` | `/api/v1/coupons/{couponId}` | Admin |
| CouponController | Delete Coupon | `DELETE` | `/api/v1/coupons/{couponId}` | Admin |
| ExpertController | List Experts | `GET` | `/api/v1/experts` | Admin |
| ExpertController | Get Expert by ID | `GET` | `/api/v1/experts/{expertId}` | Admin |
| ExpertController | Get My Profile | `GET` | `/api/v1/experts/me` | Expert |
| ExpertController | Verify Expert | `PUT` | `/api/v1/experts/{expertId}/verify` | Admin |
| AdminController | List Users | `GET` | `/api/v1/admin/users` | Admin |
| AdminController | Get User by ID | `GET` | `/api/v1/admin/users/{userId}` | Admin |
| AdminController | Update User Status | `PUT` | `/api/v1/admin/users/{userId}/status` | Admin |
| AdminController | User Attempt History | `GET` | `/api/v1/admin/users/{userId}/attempts` | Admin |
| AdminController | List Payments (Admin) | `GET` | `/api/v1/admin/payments` | Admin |
| AdminController | List Audit Logs | `GET` | `/api/v1/admin/audit-logs` | Admin |
| AdminController | Get Audit Log Entry | `GET` | `/api/v1/admin/audit-logs/{logId}` | Admin |
| NotificationController | My Notifications | `GET` | `/api/v1/notifications` | Any Authenticated |
| NotificationController | Mark as Read | `PUT` | `/api/v1/notifications/{notificationId}/read` | Any Authenticated |
| NotificationController | Mark All as Read | `PUT` | `/api/v1/notifications/read-all` | Any Authenticated |
| NotificationController | Send Notification | `POST` | `/api/v1/notifications/send` | Admin |

---

## Payment Webhook: Idempotency & HMAC Signature Verification

### HMAC Signature Verification

The webhook endpoint (`POST /api/v1/payments/webhook`) is publicly exposed but protected by HMAC-SHA256 signature verification:

1. The controller extracts the `X-HyperPay-Signature` header from the incoming request.
2. The raw request body is read and deserialized into `WebhookRequestDto`.
3. The service receives both the DTO and the raw signature header string.
4. Signature validation is the **first operation** — if it fails, a `401` is returned before any database read or write occurs.

### Idempotency

Duplicate webhook delivery is handled safely:

1. The service looks up the `Payment` record by parsing `MerchantTransactionId` (the ProExam payment UUID) from the webhook body.
2. **If the payment already has `Status == Completed` AND `HyperpayId == dto.Id`**, the webhook is silently accepted as a duplicate — `200 OK` is returned without any mutation.
3. **If the payment is not found** (e.g., invalid `MerchantTransactionId`), `200 OK` is returned with no database change — this prevents HyperPay retry storms while not leaking information to external callers.

```csharp
// Idempotency check
if (payment.Status == PaymentStatus.Completed && payment.HyperpayId == dto.Id)
    return Result.Success();
```

---

## Atomic Coupon Usage Increment

Coupon usage is incremented **only after** payment is confirmed by the HyperPay webhook (never at initiation). This prevents race conditions and double-counting:

1. **Payment Initiation** (`POST /api/v1/payments/initiate`):
   - Coupon is validated (exists, not expired, not exhausted, applicable to exam).
   - Discount is calculated and applied to the `Payment.Amount`.
   - Payment record is created with `Status = Pending`.
   - Coupon usage count is **NOT** incremented.

2. **Webhook Confirmation** (`POST /api/v1/payments/webhook`):
   - After the payment is marked `Completed`, the coupon usage is incremented using a **raw SQL atomic UPDATE**:

```sql
UPDATE coupon
SET current_usage_count = current_usage_count + 1
WHERE id = @CouponId
  AND current_usage_count < max_total_uses;
```

   - The `CouponRepository.IncrementUsageAtomicAsync` method executes this SQL via `ExecuteSqlRawInterpolatedAsync` and returns the number of affected rows.
   - If `rowsAffected == 0` (coupon exhausted between validation and webhook), the payment is rolled back to `Failed` status:

```csharp
if (payment.CouponId.HasValue)
{
    var rowsAffected = await _couponRepository.IncrementUsageAtomicAsync(payment.CouponId.Value);
    if (rowsAffected == 0)
    {
        payment.Status = PaymentStatus.Failed;
        _paymentRepository.Update(payment);
        await _paymentRepository.SaveChangesAsync();
        return Result.Success();
    }
}
```

---

## Coupon Applicability

Coupons can target specific entities via the `coupon_applicability` join table:

| TargetType | Description |
|---|---|
| `SiteWide` | Applies to all exams (no `TargetId` needed) |
| `TestBank` | Applies to all exams within a test bank |
| `Exam` | Applies to a specific exam |

Validation at payment initiation checks:
```csharp
var applicable = applicability.Any(a =>
    a.TargetType == CouponTargetType.SiteWide ||
    (a.TargetType == CouponTargetType.TestBank && a.TargetId == exam.TestBankId) ||
    (a.TargetType == CouponTargetType.Exam && a.TargetId == exam.Id));
```

---

## Files Created or Modified

### New Files
| File | Description |
|---|---|
| `ProExam.API/Controllers/PaymentController.cs` | Payment initiate, webhook, history |
| `ProExam.API/Controllers/CouponController.cs` | Coupon CRUD + validation |
| `ProExam.API/Controllers/ExpertController.cs` | Expert profile management |
| `ProExam.API/Controllers/AdminController.cs` | User/attempt/payment/audit admin endpoints |
| `ProExam.API/Controllers/NotificationController.cs` | User notification management |
| `ProExam.Application/Payments/DTOs/PaymentInitRequestDto.cs` | Initiate payment request DTO |
| `ProExam.Application/Payments/DTOs/WebhookRequestDto.cs` | HyperPay webhook payload |
| `ProExam.Application/Coupons/DTOs/CouponValidateRequestDto.cs` | Coupon validation request |
| `ProExam.Application/Admin/DTOs/UpdateUserStatusDto.cs` | User status update request |
| `ProExam.Domain/Enums/NotificationTargetType.cs` | Notification target type enum |

### Modified Files
| File | Change |
|---|---|
| `ProExam.Application/Payments/DTOs/PaymentInitiateResultDto.cs` | Added `CheckoutUrl`, `HyperpayCheckoutId` |
| `ProExam.Application/Payments/Interfaces/IPaymentService.cs` | New method signatures with signature header |
| `ProExam.Application/Payments/Services/PaymentService.cs` | Implements new interface + `GetPaymentByIdAsync` |
| `ProExam.Application/Payments/Validators/InitiatePaymentValidator.cs` | Updated to reference `PaymentInitRequestDto` |
| `ProExam.Application/Admin/Services/AdminService.cs` | Full implementation (users, attempts, audit logs) |
| `ProExam.Application/Admin/Interfaces/IAdminService.cs` | Full interface with pagination + audit |
| `ProExam.Application/Experts/Services/ExpertService.cs` | Full implementation with pagination |
| `ProExam.Application/Experts/Interfaces/IExpertService.cs` | Full interface |
| `ProExam.Application/Notifications/Services/NotificationService.cs` | Bulk send, pagination, `MarkAllAsRead` |
| `ProExam.Application/Notifications/Interfaces/INotificationService.cs` | `SendAsync` returns `int`, pagination added |
| `ProExam.Application/Notifications/DTOs/SendNotificationDto.cs` | Updated to use `NotificationTargetType` |
| `ProExam.Application/Common/Models/PagedResult.cs` | Added nullable `UnreadCount` |
| `ProExam.Application/DependencyInjection.cs` | Registered 5 new service interfaces |
