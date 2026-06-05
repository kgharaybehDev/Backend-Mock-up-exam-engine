using Microsoft.EntityFrameworkCore;
using ProExam.Domain.Entities;
using ProExam.Infrastructure.Persistence.Configurations;

namespace ProExam.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Candidate> Candidates => Set<Candidate>();
    public DbSet<Expert> Experts => Set<Expert>();
    public DbSet<TestBank> TestBanks => Set<TestBank>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<QuestionAnswer> QuestionAnswers => Set<QuestionAnswer>();
    public DbSet<QuestionOption> QuestionOptions => Set<QuestionOption>();
    public DbSet<QuestionAttachment> QuestionAttachments => Set<QuestionAttachment>();
    public DbSet<CandidateAnswer> CandidateAnswers => Set<CandidateAnswer>();
    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<ExamComposition> ExamCompositions => Set<ExamComposition>();
    public DbSet<ExamAttempt> ExamAttempts => Set<ExamAttempt>();
    public DbSet<AttemptQuestion> AttemptQuestions => Set<AttemptQuestion>();
    public DbSet<ExamReport> ExamReports => Set<ExamReport>();
    public DbSet<ReportTopicBreakdown> ReportTopicBreakdowns => Set<ReportTopicBreakdown>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<CouponApplicability> CouponApplicabilities => Set<CouponApplicability>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Feedback> Feedbacks => Set<Feedback>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new CandidateConfiguration());
        modelBuilder.ApplyConfiguration(new ExpertConfiguration());
        modelBuilder.ApplyConfiguration(new TestBankConfiguration());
        modelBuilder.ApplyConfiguration(new TopicConfiguration());
        modelBuilder.ApplyConfiguration(new QuestionConfiguration());
        modelBuilder.ApplyConfiguration(new QuestionAnswerConfiguration());
        modelBuilder.ApplyConfiguration(new QuestionOptionConfiguration());
        modelBuilder.ApplyConfiguration(new QuestionAttachmentConfiguration());
        modelBuilder.ApplyConfiguration(new CandidateAnswerConfiguration());
        modelBuilder.ApplyConfiguration(new ExamConfiguration());
        modelBuilder.ApplyConfiguration(new ExamCompositionConfiguration());
        modelBuilder.ApplyConfiguration(new ExamAttemptConfiguration());
        modelBuilder.ApplyConfiguration(new AttemptQuestionConfiguration());
        modelBuilder.ApplyConfiguration(new ExamReportConfiguration());
        modelBuilder.ApplyConfiguration(new ReportTopicBreakdownConfiguration());
        modelBuilder.ApplyConfiguration(new CouponConfiguration());
        modelBuilder.ApplyConfiguration(new CouponApplicabilityConfiguration());
        modelBuilder.ApplyConfiguration(new PaymentConfiguration());
        modelBuilder.ApplyConfiguration(new NotificationConfiguration());
        modelBuilder.ApplyConfiguration(new AuditLogConfiguration());
        modelBuilder.ApplyConfiguration(new FeedbackConfiguration());
    }
}
