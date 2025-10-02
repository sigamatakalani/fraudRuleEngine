using fraudRuleEngineService.Data;
using fraudRuleEngineService.DTOs;
using fraudRuleEngineService.Interfaces;
using fraudRuleEngineService.Models;
using Microsoft.EntityFrameworkCore;

namespace fraudRuleEngineService.Services
{
    public class FraudAnalyticsService : IFraudAnalyticsService
    {
        private readonly FraudEngineDbContext _context;
        private readonly ILogger<FraudAnalyticsService> _logger;

        public FraudAnalyticsService(
            FraudEngineDbContext context,
            ILogger<FraudAnalyticsService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<FraudRuleViolationSummaryDto> GetFraudRuleViolationSummaryAsync(DateTime fromDate, DateTime toDate)
        {
            try
            {
                _logger.LogInformation("Generating fraud rule violation summary from {FromDate} to {ToDate}", fromDate, toDate);

                // Get all flagged transactions within the date range
                var flaggedTransactions = await _context.FlaggedTransactions
                    .Include(ft => ft.Transaction)
                    .Where(ft => ft.FlaggedAt >= fromDate && ft.FlaggedAt <= toDate)
                    .ToListAsync();

                var summary = new FraudRuleViolationSummaryDto
                {
                    FromDate = fromDate,
                    ToDate = toDate,
                    TotalViolations = flaggedTransactions.Count
                };

                if (flaggedTransactions.Any())
                {
                    // Calculate rule-specific violations
                    summary.RuleViolations = await CalculateRuleViolationsAsync(flaggedTransactions);

                    // Calculate violations by risk level
                    summary.ViolationsByRiskLevel = flaggedTransactions
                        .GroupBy(ft => ft.RiskLevel.ToString())
                        .ToDictionary(g => g.Key, g => g.Count());

                    // Calculate violations by status
                    summary.ViolationsByStatus = flaggedTransactions
                        .GroupBy(ft => ft.Status.ToString())
                        .ToDictionary(g => g.Key, g => g.Count());

                    // Calculate total amount involved
                    summary.TotalAmountInvolved = flaggedTransactions.Sum(ft => ft.Transaction.Amount);

                    // Calculate unique accounts affected
                    summary.UniqueAccountsAffected = flaggedTransactions
                        .Select(ft => ft.Transaction.AccountId)
                        .Distinct()
                        .Count();
                }

                _logger.LogInformation("Generated fraud rule violation summary: {TotalViolations} violations, {UniqueAccounts} accounts affected",
                    summary.TotalViolations, summary.UniqueAccountsAffected);

                return summary;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating fraud rule violation summary");
                throw;
            }
        }

        private async Task<List<RuleViolationSummaryDto>> CalculateRuleViolationsAsync(List<FlaggedTransaction> flaggedTransactions)
        {
            // Get all fraud rules to have rule details
            var allRules = await _context.FraudRules.ToListAsync();
            var ruleDict = allRules.ToDictionary(r => r.Name, r => r);

            // Create a dictionary to track rule violations
            var ruleViolations = new Dictionary<string, RuleViolationData>();

            foreach (var flaggedTransaction in flaggedTransactions)
            {
                foreach (var ruleName in flaggedTransaction.TriggeredRules)
                {
                    if (!ruleViolations.ContainsKey(ruleName))
                    {
                        var rule = ruleDict.GetValueOrDefault(ruleName);
                        ruleViolations[ruleName] = new RuleViolationData
                        {
                            RuleId = rule?.Id ?? "unknown",
                            RuleName = ruleName,
                            RuleDescription = rule?.Description ?? "Rule details not found",
                            RiskLevel = rule?.RiskLevel.ToString() ?? "Unknown",
                            ViolationCount = 0,
                            TotalAmountInvolved = 0,
                            AccountIds = new HashSet<string>(),
                            LastViolationDate = null
                        };
                    }

                    var violation = ruleViolations[ruleName];
                    violation.ViolationCount++;
                    violation.TotalAmountInvolved += flaggedTransaction.Transaction.Amount;
                    violation.AccountIds.Add(flaggedTransaction.Transaction.AccountId);

                    if (violation.LastViolationDate == null || flaggedTransaction.FlaggedAt > violation.LastViolationDate)
                    {
                        violation.LastViolationDate = flaggedTransaction.FlaggedAt;
                    }
                }
            }

            // Convert to DTOs
            return ruleViolations.Values.Select(rv => new RuleViolationSummaryDto
            {
                RuleId = rv.RuleId,
                RuleName = rv.RuleName,
                RuleDescription = rv.RuleDescription,
                ViolationCount = rv.ViolationCount,
                RiskLevel = rv.RiskLevel,
                TotalAmountInvolved = rv.TotalAmountInvolved,
                LastViolationDate = rv.LastViolationDate,
                UniqueAccountsAffected = rv.AccountIds.Count
            })
            .OrderByDescending(rv => rv.ViolationCount)
            .ToList();
        }

        private class RuleViolationData
        {
            public string RuleId { get; set; } = string.Empty;
            public string RuleName { get; set; } = string.Empty;
            public string RuleDescription { get; set; } = string.Empty;
            public string RiskLevel { get; set; } = string.Empty;
            public int ViolationCount { get; set; }
            public decimal TotalAmountInvolved { get; set; }
            public HashSet<string> AccountIds { get; set; } = new();
            public DateTime? LastViolationDate { get; set; }
        }
    }
}