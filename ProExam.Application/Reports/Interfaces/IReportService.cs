using ProExam.Application.Common.Models;
using ProExam.Application.Reports.DTOs;

namespace ProExam.Application.Reports.Interfaces;

public interface IReportService
{
    Task<Result<ReportQueryResult>> GetReportByAttemptIdAsync(Guid attemptId, Guid userId);
    Task GenerateReportAsync(Guid attemptId);
}
