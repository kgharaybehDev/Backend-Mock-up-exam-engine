using FluentValidation.AspNetCore;
using Microsoft.Extensions.DependencyInjection;
using ProExam.Application.Auth.Interfaces;
using ProExam.Application.Auth.Services;
using ProExam.Application.Candidates.Interfaces;
using ProExam.Application.Candidates.Services;
using ProExam.Application.Exams.Interfaces;
using ProExam.Application.Exams.Services;
using ProExam.Application.Questions.Interfaces;
using ProExam.Application.Questions.Services;
using ProExam.Application.Reports.Interfaces;
using ProExam.Application.Reports.Services;
using ProExam.Application.TestBanks.Interfaces;
using ProExam.Application.TestBanks.Services;
using ProExam.Application.Admin.Interfaces;
using ProExam.Application.Admin.Services;
using ProExam.Application.Coupons.Interfaces;
using ProExam.Application.Coupons.Services;
using ProExam.Application.Experts.Interfaces;
using ProExam.Application.Experts.Services;
using ProExam.Application.Notifications.Interfaces;
using ProExam.Application.Notifications.Services;
using ProExam.Application.Payments.Interfaces;
using ProExam.Application.Payments.Services;

namespace ProExam.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddFluentValidationAutoValidation();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICandidateService, CandidateService>();
        services.AddScoped<ITestBankService, TestBankService>();
        services.AddScoped<ITopicService, TopicService>();
        services.AddScoped<IQuestionService, QuestionService>();
        services.AddScoped<IExamService, ExamService>();
        services.AddScoped<IAttemptService, AttemptService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<ICouponService, CouponService>();
        services.AddScoped<IExpertService, ExpertService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<INotificationService, NotificationService>();

        return services;
    }
}
