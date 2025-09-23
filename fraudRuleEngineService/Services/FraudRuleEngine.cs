using fraudRuleEngineService.Interfaces;
using fraudRuleEngineService.Models;
using Microsoft.Extensions.Options;
using System.Reflection;
using System.Text.Json;

namespace fraudRuleEngineService.Services
{
    public class FraudRuleEngine : IFraudRuleEngine
    {
        private readonly ILogger<FraudRuleEngine> _logger;
        private readonly IOptionsMonitor<FraudRuleConfiguration> _rulesConfig;
        private readonly ITransactionHistoryService _historyService;

        public FraudRuleEngine(
            ILogger<FraudRuleEngine> logger,
            IOptionsMonitor<FraudRuleConfiguration> rulesConfig,
            ITransactionHistoryService historyService)
        {
            _logger = logger;
            _rulesConfig = rulesConfig;
            _historyService = historyService;
        }

        public async Task<FraudAnalysisResult> AnalyzeTransactionAsync(Transaction transaction)
        {
            var result = new FraudAnalysisResult();
            var rules = _rulesConfig.CurrentValue.Rules.Where(r => r.IsEnabled).OrderByDescending(r => r.Priority);

            foreach (var rule in rules)
            {
                try
                {
                    if (await EvaluateRuleAsync(transaction, rule))
                    {
                        result.TriggeredRules.Add(rule.Name);
                        if (rule.RiskLevel > result.RiskLevel)
                        {
                            result.RiskLevel = rule.RiskLevel;
                        }
                        result.IsFraud = true;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error evaluating rule {RuleId} for transaction {TransactionId}", 
                        rule.Id, transaction.Id);
                }
            }

            return result;
        }

        private async Task<bool> EvaluateRuleAsync(Transaction transaction, FraudRule rule)
        {
            if (!rule.Conditions.Any()) return false;

            bool? currentResult = null;
            LogicalOperator? nextOperator = null;

            foreach (var condition in rule.Conditions)
            {
                //var conditionResult = await EvaluateConditionAsync(transaction, condition);

                var fieldValue = GetFieldValue(transaction, condition.Field);

                // Handle special fields that require historical data
                if (condition.Field.StartsWith("history."))
                {
                    return await EvaluateHistoricalConditionAsync(transaction, condition);
                }

                var conditionResult = EvaluateComparison(fieldValue, condition.Operator, condition.Value);


                if (currentResult == null)
                {
                    currentResult = conditionResult;
                }
                else
                {
                    currentResult = nextOperator switch
                    {
                        LogicalOperator.And => currentResult.Value && conditionResult,
                        LogicalOperator.Or => currentResult.Value || conditionResult,
                        _ => currentResult.Value && conditionResult
                    };
                }

                nextOperator = condition.LogicalOperator;
            }

            return currentResult ?? false;
        }

        //private async Task<bool> EvaluateConditionAsync(Transaction transaction, RuleCondition condition)
        //{
           
        //}

        private async Task<bool> EvaluateHistoricalConditionAsync(Transaction transaction, RuleCondition condition)
        {
            return condition.Field switch
            {
                "history.transactionCountLast24Hours" => await EvaluateTransactionCountAsync(transaction, 24, condition),
                "history.totalAmountLast24Hours" => await EvaluateTotalAmountAsync(transaction, 24, condition),
                "history.distinctMerchantsLast24Hours" => await EvaluateDistinctMerchantsAsync(transaction, 24, condition),
                _ => false
            };
        }

        private async Task<bool> EvaluateTransactionCountAsync(Transaction transaction, int hours, RuleCondition condition)
        {
            var count = await _historyService.GetTransactionCountAsync(transaction.AccountId, DateTime.UtcNow.AddHours(-hours));
            return EvaluateComparison(count, condition.Operator, condition.Value);
        }

        private async Task<bool> EvaluateTotalAmountAsync(Transaction transaction, int hours, RuleCondition condition)
        {
            var total = await _historyService.GetTotalAmountAsync(transaction.AccountId, DateTime.UtcNow.AddHours(-hours));
            return EvaluateComparison(total, condition.Operator, condition.Value);
        }

        private async Task<bool> EvaluateDistinctMerchantsAsync(Transaction transaction, int hours, RuleCondition condition)
        {
            var count = await _historyService.GetDistinctMerchantCountAsync(transaction.AccountId, DateTime.UtcNow.AddHours(-hours));
            return EvaluateComparison(count, condition.Operator, condition.Value);
        }

        private static object? GetFieldValue(Transaction transaction, string fieldPath)
        {
            var parts = fieldPath.Split('.');
            object? current = transaction;

            foreach (var part in parts)
            {
                if (current == null) return null;

                var property = current.GetType().GetProperty(part, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);
                if (property != null)
                {
                    current = property.GetValue(current);
                }
                else if (current is Dictionary<string, object> dict && dict.ContainsKey(part))
                {
                    current = dict[part];
                }
                else
                {
                    return null;
                }
            }

            return current;
        }

        private static bool EvaluateComparison(object? fieldValue, ComparisonOperator op, object expectedValue)
        {
            if (fieldValue == null) return op == ComparisonOperator.NotEquals;

            try
            {
                return op switch
                {
                    ComparisonOperator.Equals => fieldValue.Equals(Convert.ChangeType(expectedValue, fieldValue.GetType())),
                    ComparisonOperator.NotEquals => !fieldValue.Equals(Convert.ChangeType(expectedValue, fieldValue.GetType())),
                    ComparisonOperator.GreaterThan => Comparer<object>.Default.Compare(fieldValue, Convert.ChangeType(expectedValue, fieldValue.GetType())) > 0,
                    ComparisonOperator.LessThan => Comparer<object>.Default.Compare(fieldValue, Convert.ChangeType(expectedValue, fieldValue.GetType())) < 0,
                    ComparisonOperator.GreaterThanOrEqual => Comparer<object>.Default.Compare(fieldValue, Convert.ChangeType(expectedValue, fieldValue.GetType())) >= 0,
                    ComparisonOperator.LessThanOrEqual => Comparer<object>.Default.Compare(fieldValue, Convert.ChangeType(expectedValue, fieldValue.GetType())) <= 0,
                    ComparisonOperator.Contains => fieldValue.ToString()?.Contains(expectedValue.ToString() ?? "") ?? false,
                    ComparisonOperator.NotContains => !(fieldValue.ToString()?.Contains(expectedValue.ToString() ?? "") ?? false),
                    ComparisonOperator.In => IsInArray(fieldValue, expectedValue),
                    ComparisonOperator.NotIn => !IsInArray(fieldValue, expectedValue),
                    _ => false
                };
            }
            catch
            {
                return false;
            }
        }

        private static bool IsInArray(object fieldValue, object expectedValue)
        {
            if (expectedValue is JsonElement jsonElement && jsonElement.ValueKind == JsonValueKind.Array)
            {
                return jsonElement.EnumerateArray().Any(item => item.ToString() == fieldValue.ToString());
            }
            
            if (expectedValue is IEnumerable<object> enumerable)
            {
                return enumerable.Any(item => item.ToString() == fieldValue.ToString());
            }

            return false;
        }

        public Task ReloadRulesAsync()
        {
            // Rules are automatically reloaded via IOptionsMonitor
            _logger.LogInformation("Fraud rules reloaded");
            return Task.CompletedTask;
        }
    }
}