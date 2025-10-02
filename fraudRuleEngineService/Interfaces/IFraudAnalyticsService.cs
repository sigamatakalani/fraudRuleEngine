using fraudRuleEngineService.DTOs;

namespace fraudRuleEngineService.Interfaces
{
    public interface IFraudAnalyticsService
    {
        Task<FraudRuleViolationSummaryDto> GetFraudRuleViolationSummaryAsync(DateTime fromDate, DateTime toDate);
    }
}