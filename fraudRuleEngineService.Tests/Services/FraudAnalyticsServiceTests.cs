using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using fraudRuleEngineService.Data;
using fraudRuleEngineService.Models;
using fraudRuleEngineService.Services;
using fraudRuleEngineService.Tests.Helpers;
using FluentAssertions;
using Moq;

namespace fraudRuleEngineService.Tests.Services
{
    public class FraudAnalyticsServiceTests : DatabaseTestBase
    {
        private readonly FraudAnalyticsService _service;
        private readonly Mock<ILogger<FraudAnalyticsService>> _mockLogger;

        public FraudAnalyticsServiceTests()
        {
            _mockLogger = new Mock<ILogger<FraudAnalyticsService>>();
            _service = new FraudAnalyticsService(Context, _mockLogger.Object);
        }

        [Fact]
        public async Task GetFraudRuleViolationSummaryAsync_ShouldReturnEmptyResults_WhenNoViolations()
        {
            // Arrange
            var fromDate = DateTime.UtcNow.Date.AddDays(-7);
            var toDate = DateTime.UtcNow.Date;

            // Act
            var result = await _service.GetFraudRuleViolationSummaryAsync(fromDate, toDate);

            // Assert
            result.Should().NotBeNull();
            result.FromDate.Should().Be(fromDate);
            result.ToDate.Should().Be(toDate);
            result.TotalViolations.Should().Be(0);
            result.RuleViolations.Should().BeEmpty();
            result.ViolationsByRiskLevel.Should().BeEmpty();
            result.ViolationsByStatus.Should().BeEmpty();
            result.TotalAmountInvolved.Should().Be(0);
            result.UniqueAccountsAffected.Should().Be(0);
        }

        [Fact]
        public async Task GetFraudRuleViolationSummaryAsync_ShouldReturnCorrectSummary_WhenViolationsExist()
        {
            // Arrange
            var fromDate = DateTime.UtcNow.Date.AddDays(-7);
            var toDate = DateTime.UtcNow.Date;

            // Create test data
            var transaction1 = TestDataHelper.CreateValidTransaction(amount: 1000m);
            var transaction2 = TestDataHelper.CreateValidTransaction(amount: 2000m);
            transaction2.AccountId = "different-account";

            await Context.Transactions.AddRangeAsync(transaction1, transaction2);
            await Context.SaveChangesAsync();

            var flaggedTransaction1 = new FlaggedTransaction
            {
                TransactionId = transaction1.Id,
                Transaction = transaction1,
                TriggeredRules = new List<string> { "High Amount Transaction", "Suspicious Pattern" },
                RiskLevel = FraudRiskLevel.High,
                FlaggedAt = DateTime.UtcNow.AddDays(-2),
                Status = FraudStatus.Pending
            };

            var flaggedTransaction2 = new FlaggedTransaction
            {
                TransactionId = transaction2.Id,
                Transaction = transaction2,
                TriggeredRules = new List<string> { "High Amount Transaction" },
                RiskLevel = FraudRiskLevel.Medium,
                FlaggedAt = DateTime.UtcNow.AddDays(-1),
                Status = FraudStatus.Rejected
            };

            await Context.FlaggedTransactions.AddRangeAsync(flaggedTransaction1, flaggedTransaction2);

            // Add corresponding fraud rules
            var rules = new List<FraudRule>
            {
                new FraudRule
                {
                    Id = "rule1",
                    Name = "High Amount Transaction",
                    Description = "Detects high amount transactions",
                    RiskLevel = FraudRiskLevel.High,
                    IsEnabled = true
                },
                new FraudRule
                {
                    Id = "rule2",
                    Name = "Suspicious Pattern",
                    Description = "Detects suspicious transaction patterns",
                    RiskLevel = FraudRiskLevel.Medium,
                    IsEnabled = true
                }
            };

            await Context.FraudRules.AddRangeAsync(rules);
            await Context.SaveChangesAsync();

            // Act
            var result = await _service.GetFraudRuleViolationSummaryAsync(fromDate, toDate);

            // Assert
            result.Should().NotBeNull();
            result.TotalViolations.Should().Be(2);
            result.TotalAmountInvolved.Should().Be(3000m);
            result.UniqueAccountsAffected.Should().Be(2);

            result.RuleViolations.Should().HaveCount(2);
            
            var highAmountRule = result.RuleViolations.First(r => r.RuleName == "High Amount Transaction");
            highAmountRule.ViolationCount.Should().Be(2);
            highAmountRule.TotalAmountInvolved.Should().Be(3000m);
            highAmountRule.UniqueAccountsAffected.Should().Be(2);

            var suspiciousPatternRule = result.RuleViolations.First(r => r.RuleName == "Suspicious Pattern");
            suspiciousPatternRule.ViolationCount.Should().Be(1);
            suspiciousPatternRule.TotalAmountInvolved.Should().Be(1000m);
            suspiciousPatternRule.UniqueAccountsAffected.Should().Be(1);

            result.ViolationsByRiskLevel.Should().ContainKeys("High", "Medium");
            result.ViolationsByRiskLevel["High"].Should().Be(1);
            result.ViolationsByRiskLevel["Medium"].Should().Be(1);

            result.ViolationsByStatus.Should().ContainKeys("Pending", "Rejected");
            result.ViolationsByStatus["Pending"].Should().Be(1);
            result.ViolationsByStatus["Rejected"].Should().Be(1);
        }

        [Fact]
        public async Task GetFraudRuleViolationSummaryAsync_ShouldFilterByDateRange_Correctly()
        {
            // Arrange
            var fromDate = DateTime.UtcNow.Date.AddDays(-3);
            var toDate = DateTime.UtcNow.Date.AddDays(-1);

            // Create test data
            var transaction1 = TestDataHelper.CreateValidTransaction();
            var transaction2 = TestDataHelper.CreateValidTransaction();
            var transaction3 = TestDataHelper.CreateValidTransaction();

            await Context.Transactions.AddRangeAsync(transaction1, transaction2, transaction3);
            await Context.SaveChangesAsync();

            // Create flagged transactions - only one should be in range
            var flaggedInRange = new FlaggedTransaction
            {
                TransactionId = transaction1.Id,
                Transaction = transaction1,
                TriggeredRules = new List<string> { "Test Rule" },
                RiskLevel = FraudRiskLevel.Low,
                FlaggedAt = DateTime.UtcNow.AddDays(-2), // In range
                Status = FraudStatus.Pending
            };

            var flaggedOutOfRange1 = new FlaggedTransaction
            {
                TransactionId = transaction2.Id,
                Transaction = transaction2,
                TriggeredRules = new List<string> { "Test Rule" },
                RiskLevel = FraudRiskLevel.Low,
                FlaggedAt = DateTime.UtcNow.AddDays(-5), // Before range
                Status = FraudStatus.Pending
            };

            var flaggedOutOfRange2 = new FlaggedTransaction
            {
                TransactionId = transaction3.Id,
                Transaction = transaction3,
                TriggeredRules = new List<string> { "Test Rule" },
                RiskLevel = FraudRiskLevel.Low,
                FlaggedAt = DateTime.UtcNow, // After range
                Status = FraudStatus.Pending
            };

            await Context.FlaggedTransactions.AddRangeAsync(flaggedInRange, flaggedOutOfRange1, flaggedOutOfRange2);
            await Context.SaveChangesAsync();

            // Act
            var result = await _service.GetFraudRuleViolationSummaryAsync(fromDate, toDate);

            // Assert
            result.Should().NotBeNull();
            result.TotalViolations.Should().Be(1); // Only one should be in range
        }

        [Fact]
        public async Task GetFraudRuleViolationSummaryAsync_ShouldHandleUnknownRules_Gracefully()
        {
            // Arrange
            var fromDate = DateTime.UtcNow.Date.AddDays(-7);
            var toDate = DateTime.UtcNow.Date;

            var transaction = TestDataHelper.CreateValidTransaction();
            await Context.Transactions.AddAsync(transaction);
            await Context.SaveChangesAsync();

            var flaggedTransaction = new FlaggedTransaction
            {
                TransactionId = transaction.Id,
                Transaction = transaction,
                TriggeredRules = new List<string> { "Non-existent Rule" },
                RiskLevel = FraudRiskLevel.Low,
                FlaggedAt = DateTime.UtcNow.AddDays(-1),
                Status = FraudStatus.Pending
            };

            await Context.FlaggedTransactions.AddAsync(flaggedTransaction);
            await Context.SaveChangesAsync();

            // Act
            var result = await _service.GetFraudRuleViolationSummaryAsync(fromDate, toDate);

            // Assert
            result.Should().NotBeNull();
            result.TotalViolations.Should().Be(1);
            result.RuleViolations.Should().HaveCount(1);
            
            var rule = result.RuleViolations.First();
            rule.RuleId.Should().Be("unknown");
            rule.RuleName.Should().Be("Non-existent Rule");
            rule.RuleDescription.Should().Be("Rule details not found");
            rule.RiskLevel.Should().Be("Unknown");
        }
    }
}