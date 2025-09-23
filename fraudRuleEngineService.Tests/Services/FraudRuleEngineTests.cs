using fraudRuleEngineService.Tests.Helpers;
using Microsoft.Extensions.Options;

namespace fraudRuleEngineService.Tests.Services
{
    public class FraudRuleEngineTests
    {
        private readonly Mock<ILogger<FraudRuleEngine>> _mockLogger;
        private readonly Mock<ITransactionHistoryService> _mockHistoryService;
        private readonly Mock<IOptionsMonitor<FraudRuleConfiguration>> _mockOptions;
        private readonly FraudRuleEngine _fraudRuleEngine;
        private readonly FraudRuleConfiguration _testRules;

        public FraudRuleEngineTests()
        {
            _mockLogger = new Mock<ILogger<FraudRuleEngine>>();
            _mockHistoryService = new Mock<ITransactionHistoryService>();
            _mockOptions = new Mock<IOptionsMonitor<FraudRuleConfiguration>>();
            _testRules = TestDataHelper.CreateTestFraudRules();
            
            _mockOptions.Setup(x => x.CurrentValue).Returns(_testRules);
            
            _fraudRuleEngine = new FraudRuleEngine(
                _mockLogger.Object,
                _mockOptions.Object,
                _mockHistoryService.Object);
        }

        [Fact]
        public async Task AnalyzeTransactionAsync_ShouldReturnNoFraudForLowAmountTransaction()
        {
            // Arrange
            var transaction = TestDataHelper.CreateValidTransaction(amount: 500m);

            // Act
            var result = await _fraudRuleEngine.AnalyzeTransactionAsync(transaction);

            // Assert
            result.Should().NotBeNull();
            result.IsFraud.Should().BeFalse();
            result.TriggeredRules.Should().BeEmpty();
            result.RiskLevel.Should().Be(FraudRiskLevel.Low);
        }

        [Fact]
        public async Task AnalyzeTransactionAsync_ShouldDetectHighAmountFraud()
        {
            // Arrange
            var transaction = TestDataHelper.CreateValidTransaction(amount: 15000m);

            // Act
            var result = await _fraudRuleEngine.AnalyzeTransactionAsync(transaction);

            // Assert
            result.Should().NotBeNull();
            result.IsFraud.Should().BeTrue();
            result.TriggeredRules.Should().Contain("High Amount Transaction");
            result.RiskLevel.Should().Be(FraudRiskLevel.High);
        }

        [Fact]
        public async Task AnalyzeTransactionAsync_ShouldDetectInternationalTransaction()
        {
            // Arrange
            var transaction = TestDataHelper.CreateValidTransaction();
            transaction.Location = "New York, US"; // Location without "ZA"

            // Act
            var result = await _fraudRuleEngine.AnalyzeTransactionAsync(transaction);

            // Assert
            result.Should().NotBeNull();
            result.IsFraud.Should().BeTrue();
            result.TriggeredRules.Should().Contain("International Transaction");
            result.RiskLevel.Should().Be(FraudRiskLevel.Low);
        }

        [Fact]
        public async Task AnalyzeTransactionAsync_ShouldDetectFrequentTransactions()
        {
            // Arrange
            var transaction = TestDataHelper.CreateValidTransaction();
            
            _mockHistoryService
                .Setup(x => x.GetTransactionCountAsync(transaction.AccountId, It.IsAny<DateTime>()))
                .ReturnsAsync(10); // More than 5 transactions

            // Act
            var result = await _fraudRuleEngine.AnalyzeTransactionAsync(transaction);

            // Assert
            result.Should().NotBeNull();
            result.IsFraud.Should().BeTrue();
            result.TriggeredRules.Should().Contain("Frequent Transactions");
            result.RiskLevel.Should().Be(FraudRiskLevel.Medium);
        }

        [Fact]
        public async Task AnalyzeTransactionAsync_ShouldSelectHighestRiskLevel()
        {
            // Arrange
            var transaction = TestDataHelper.CreateValidTransaction(amount: 15000m);
            transaction.Location = "New York, US"; // Triggers both high and low risk rules

            // Act
            var result = await _fraudRuleEngine.AnalyzeTransactionAsync(transaction);

            // Assert
            result.Should().NotBeNull();
            result.IsFraud.Should().BeTrue();
            result.TriggeredRules.Should().HaveCount(2);
            result.TriggeredRules.Should().Contain("High Amount Transaction");
            result.TriggeredRules.Should().Contain("International Transaction");
            result.RiskLevel.Should().Be(FraudRiskLevel.High); // Highest risk level
        }

        [Fact]
        public async Task AnalyzeTransactionAsync_ShouldIgnoreDisabledRules()
        {
            // Arrange
            var disabledRuleConfig = TestDataHelper.CreateTestFraudRules();
            disabledRuleConfig.Rules.First().IsEnabled = false; // Disable high amount rule
            
            _mockOptions.Setup(x => x.CurrentValue).Returns(disabledRuleConfig);
            
            var fraudEngine = new FraudRuleEngine(
                _mockLogger.Object,
                _mockOptions.Object,
                _mockHistoryService.Object);
            
            var transaction = TestDataHelper.CreateValidTransaction(amount: 15000m);

            // Act
            var result = await fraudEngine.AnalyzeTransactionAsync(transaction);

            // Assert
            result.Should().NotBeNull();
            result.IsFraud.Should().BeFalse();
            result.TriggeredRules.Should().BeEmpty();
        }

        [Fact]
        public async Task AnalyzeTransactionAsync_ShouldHandleExceptionInRuleEvaluation()
        {
            // Arrange
            var transaction = TestDataHelper.CreateValidTransaction();
            
            _mockHistoryService
                .Setup(x => x.GetTransactionCountAsync(It.IsAny<string>(), It.IsAny<DateTime>()))
                .ThrowsAsync(new Exception("Database error"));

            // Act
            var result = await _fraudRuleEngine.AnalyzeTransactionAsync(transaction);

            // Assert
            result.Should().NotBeNull();
            // Should not crash and should log the error
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Error evaluating rule")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.AtLeastOnce);
        }

        [Fact]
        public async Task AnalyzeTransactionAsync_ShouldHandleEmptyRuleConditions()
        {
            // Arrange
            var emptyRuleConfig = new FraudRuleConfiguration
            {
                Rules = new List<FraudRule>
                {
                    new FraudRule
                    {
                        Id = Guid.NewGuid().ToString(),
                        Name = "Empty Rule",
                        IsEnabled = true,
                        Priority = 1,
                        RiskLevel = FraudRiskLevel.High,
                        Conditions = new List<RuleCondition>() // Empty conditions
                    }
                }
            };
            
            _mockOptions.Setup(x => x.CurrentValue).Returns(emptyRuleConfig);
            
            var fraudEngine = new FraudRuleEngine(
                _mockLogger.Object,
                _mockOptions.Object,
                _mockHistoryService.Object);
            
            var transaction = TestDataHelper.CreateValidTransaction();

            // Act
            var result = await fraudEngine.AnalyzeTransactionAsync(transaction);

            // Assert
            result.Should().NotBeNull();
            result.IsFraud.Should().BeFalse();
            result.TriggeredRules.Should().BeEmpty();
        }

        [Fact]
        public async Task ReloadRulesAsync_ShouldLogInformation()
        {
            // Act
            await _fraudRuleEngine.ReloadRulesAsync();

            // Assert
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Fraud rules reloaded")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Theory]
        [InlineData(0, 100, 100, true)]   // ComparisonOperator.Equals
        [InlineData(0, 100, 200, false)]  // ComparisonOperator.Equals
        [InlineData(2, 200, 100, true)]   // ComparisonOperator.GreaterThan
        [InlineData(2, 100, 200, false)]  // ComparisonOperator.GreaterThan
        [InlineData(3, 100, 200, true)]   // ComparisonOperator.LessThan
        [InlineData(3, 200, 100, false)]  // ComparisonOperator.LessThan
        [InlineData(4, 100, 100, true)]   // ComparisonOperator.GreaterThanOrEqual
        [InlineData(5, 100, 100, true)]   // ComparisonOperator.LessThanOrEqual
        public async Task AnalyzeTransactionAsync_ShouldEvaluateNumericComparisonsCorrectly(
            int operatorValue, double transactionAmount, double ruleAmount, bool shouldTrigger)
        {
            // Arrange
            var op = (ComparisonOperator)operatorValue;
            var customRule = new FraudRuleConfiguration
            {
                Rules = new List<FraudRule>
                {
                    new FraudRule
                    {
                        Id = Guid.NewGuid().ToString(),
                        Name = "Custom Amount Rule",
                        IsEnabled = true,
                        Priority = 1,
                        RiskLevel = FraudRiskLevel.Medium,
                        Conditions = new List<RuleCondition>
                        {
                            new RuleCondition
                            {
                                Field = "Amount",
                                Operator = op,
                                Value = (decimal)ruleAmount
                            }
                        }
                    }
                }
            };
            
            _mockOptions.Setup(x => x.CurrentValue).Returns(customRule);
            
            var fraudEngine = new FraudRuleEngine(
                _mockLogger.Object,
                _mockOptions.Object,
                _mockHistoryService.Object);
            
            var transaction = TestDataHelper.CreateValidTransaction(amount: (decimal)transactionAmount);

            // Act
            var result = await fraudEngine.AnalyzeTransactionAsync(transaction);

            // Assert
            result.IsFraud.Should().Be(shouldTrigger);
            if (shouldTrigger)
            {
                result.TriggeredRules.Should().Contain("Custom Amount Rule");
            }
            else
            {
                result.TriggeredRules.Should().BeEmpty();
            }
        }
    }
}