using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProExam.Application.Common.Interfaces;
using ProExam.Domain.Interfaces.Repositories;
using ProExam.Domain.Interfaces.Services;
using ProExam.Infrastructure.Cache;
using ProExam.Infrastructure.ExternalServices.Email;
using ProExam.Infrastructure.Persistence;
using ProExam.Infrastructure.Persistence.Repositories;
using ProExam.Infrastructure.Services;
using StackExchange.Redis;
using Hangfire;
using Hangfire.PostgreSql;

namespace ProExam.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, bool isDevelopment)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        if (isDevelopment)
        {
            services.AddDistributedMemoryCache();
            services.AddScoped<IRedisSessionService, MemorySessionService>();
        }
        else
        {
            services.AddSingleton<IConnectionMultiplexer>(sp =>
                ConnectionMultiplexer.Connect(configuration.GetConnectionString("Redis") ?? "localhost:6379"));
            services.AddScoped<IRedisSessionService, RedisSessionService>();
        }
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICandidateRepository, CandidateRepository>();
        services.AddScoped<IExpertRepository, ExpertRepository>();
        services.AddScoped<ITestBankRepository, TestBankRepository>();
        services.AddScoped<ITopicRepository, TopicRepository>();
        services.AddScoped<IQuestionRepository, QuestionRepository>();
        services.AddScoped<IExamRepository, ExamRepository>();
        services.AddScoped<IExamCompositionRepository, ExamCompositionRepository>();
        services.AddScoped<IExamAttemptRepository, ExamAttemptRepository>();
        services.AddScoped<IAttemptQuestionRepository, AttemptQuestionRepository>();
        services.AddScoped<IExamReportRepository, ExamReportRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<ICouponRepository, CouponRepository>();
        services.AddScoped<ICouponApplicabilityRepository, CouponApplicabilityRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IFeedbackRepository, FeedbackRepository>();
        services.AddScoped<IQuestionOptionRepository, QuestionOptionRepository>();
        services.AddScoped<IReportTopicBreakdownRepository, ReportTopicBreakdownRepository>();
        services.AddScoped<ICandidateAnswerRepository, CandidateAnswerRepository>();
        services.AddScoped<IQuestionAttachmentRepository, QuestionAttachmentRepository>();

        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<IDateTimeService, DateTimeService>();

        services.AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>("database");

        if (!isDevelopment)
            services.AddHealthChecks()
                .AddRedis(configuration.GetConnectionString("Redis") ?? "localhost:6379", "redis");

        services.AddHangfire(config =>
            config.UsePostgreSqlStorage(
                configuration.GetConnectionString("DefaultConnection"),
                new PostgreSqlStorageOptions { PrepareSchemaIfNecessary = true, SchemaName = "hangfire" }));

        services.AddHangfireServer();

        return services;
    }
}
