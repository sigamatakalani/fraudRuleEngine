using fraudRuleEngineService.Models;

namespace fraudRuleEngineService.Interfaces
{
    public interface IFraudRuleEngine
    {
        Task<FraudAnalysisResult> AnalyzeTransactionAsync(Transaction transaction);
        Task ReloadRulesAsync();
    }

    public class FraudAnalysisResult
    {
        public bool IsFraud { get; set; }
        public List<string> TriggeredRules { get; set; } = new();
        public FraudRiskLevel RiskLevel { get; set; } = FraudRiskLevel.Low;
    }
}