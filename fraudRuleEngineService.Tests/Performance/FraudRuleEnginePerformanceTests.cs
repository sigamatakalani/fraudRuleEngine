using System.Diagnostics;
using fraudRuleEngineService.Tests.Helpers;
using Microsoft.Extensions.Options;

namespace fraudRuleEngineService.Tests.Performance
{
    public class FraudRuleEnginePerformanceTests
    {
        private readonly Mock<ILogger<FraudRuleEngine>> _mockLogger;
        private readonly Mock<ITransactionHistoryService> _mockHistoryService;
        private readonly Mock<IOptionsMonitor<FraudRuleConfiguration>> _mockOptions;
        private readonly FraudRuleEngine _fraudRuleEngine;

        public FraudRuleEnginePerformanceTests()
        {
            _mockLogger = new Mock<ILogger<FraudRuleEngine>>();
            _mockHistoryService = new Mock<ITransactionHistoryService>();
            _mockOptions = new Mock<IOptionsMonitor<FraudRuleConfiguration>>();
            
            var testRules = TestDataHelper.CreateTestFraudRules();
            _mockOptions.Setup(x => x.CurrentValue).Returns(testRules);
            
            _fraudRuleEngine = new FraudRuleEngine(
                _mockLogger.Object,
                _mockOptions.Object,
                _mockHistoryService.Object);
        }

        [Fact]
        public async Task AnalyzeTransactionAsync_ShouldHandleHighVolumeTransactions()
        {
            // Arrange
            const int transactionCount = 1000;
            var transactions = new List<Transaction>();
            
            for (int i = 0; i < transactionCount; i++)
            {
                transactions.Add(TestDataHelper.CreateValidTransaction(
                    accountId: $"ACC{i:D6}",
                    amount: 100m + (i % 500), // Vary amounts
                    merchantId: $"MERCHANT{i % 10:D3}"
                ));
            }

            // Setup history service to return random values
            _mockHistoryService
                .Setup(x => x.GetTransactionCountAsync(It.IsAny<string>(), It.IsAny<DateTime>()))
                .ReturnsAsync(() => Random.Shared.Next(0, 10));

            // Act
            var stopwatch = Stopwatch.StartNew();
            var tasks = transactions.Select(transaction => _fraudRuleEngine.AnalyzeTransactionAsync(transaction));
            var results = await Task.WhenAll(tasks);
            stopwatch.Stop();

            // Assert
            results.Should().HaveCount(transactionCount);
            results.Should().AllSatisfy(result => result.Should().NotBeNull());
            
            // Performance assertion - should process 1000 transactions in reasonable time
            stopwatch.ElapsedMilliseconds.Should().BeLessThan(5000, 
                "Fraud analysis should be fast enough for real-time processing");
            
            // Verify some transactions were flagged (those with higher amounts)
            var flaggedCount = results.Count(r => r.IsFraud);
            flaggedCount.Should().BeGreaterThan(0, "Some high-amount transactions should be flagged");
        }

        [Fact]
        public async Task AnalyzeTransactionAsync_ShouldMaintainAccuracyUnderLoad()
        {
            // Arrange
            const int transactionCount = 100;
            const decimal highAmount = 15000m;
            const decimal lowAmount = 100m;
            
            var highAmountTransactions = Enumerable.Range(0, transactionCount / 2)
                .Select(i => TestDataHelper.CreateValidTransaction(amount: highAmount))
                .ToList();
                
            var lowAmountTransactions = Enumerable.Range(0, transactionCount / 2)
                .Select(i => TestDataHelper.CreateValidTransaction(amount: lowAmount))
                .ToList();

            var allTransactions = highAmountTransactions.Concat(lowAmountTransactions).ToList();

            // Act
            var results = new List<FraudAnalysisResult>();
            foreach (var transaction in allTransactions)
            {
                var result = await _fraudRuleEngine.AnalyzeTransactionAsync(transaction);
                results.Add(result);
            }

            // Assert
            var highAmountResults = results.Take(transactionCount / 2).ToList();
            var lowAmountResults = results.Skip(transactionCount / 2).ToList();

            // All high amount transactions should be flagged
            highAmountResults.Should().AllSatisfy(result => 
            {
                result.IsFraud.Should().BeTrue();
                result.TriggeredRules.Should().Contain("High Amount Transaction");
                result.RiskLevel.Should().Be(FraudRiskLevel.High);
            });

            // Low amount transactions should not be flagged for amount rule
            lowAmountResults.Should().AllSatisfy(result => 
            {
                if (result.IsFraud)
                {
                    result.TriggeredRules.Should().NotContain("High Amount Transaction");
                }
            });
        }

        [Fact]
        public async Task AnalyzeTransactionAsync_ShouldHandleConcurrentRequests()
        {
            // Arrange
            const int concurrentRequests = 50;
            var transactions = Enumerable.Range(0, concurrentRequests)
                .Select(i => TestDataHelper.CreateValidTransaction(
                    accountId: $"CONCURRENT_ACC{i:D3}",
                    amount: (i % 2 == 0) ? 15000m : 100m // Alternate between high and low amounts
                ))
                .ToList();

            // Act
            var tasks = transactions.Select(transaction => 
                Task.Run(async () => await _fraudRuleEngine.AnalyzeTransactionAsync(transaction)));
            
            var stopwatch = Stopwatch.StartNew();
            var results = await Task.WhenAll(tasks);
            stopwatch.Stop();

            // Assert
            results.Should().HaveCount(concurrentRequests);
            results.Should().AllSatisfy(result => result.Should().NotBeNull());
            
            // Verify concurrent processing didn't break accuracy
            var highAmountResults = results.Where((r, index) => index % 2 == 0).ToList();
            var lowAmountResults = results.Where((r, index) => index % 2 == 1).ToList();

            highAmountResults.Should().AllSatisfy(result => result.IsFraud.Should().BeTrue());
            
            // Processing should complete in reasonable time even with concurrency
            stopwatch.ElapsedMilliseconds.Should().BeLessThan(3000);
        }

        [Theory]
        [InlineData(10)]
        [InlineData(100)]
        [InlineData(500)]
        public async Task AnalyzeTransactionAsync_ShouldScaleLinearlyWithTransactionCount(int transactionCount)
        {
            // Arrange
            var transactions = Enumerable.Range(0, transactionCount)
                .Select(i => TestDataHelper.CreateValidTransaction(accountId: $"SCALE_ACC{i:D6}"))
                .ToList();

            // Act
            var stopwatch = Stopwatch.StartNew();
            var tasks = transactions.Select(t => _fraudRuleEngine.AnalyzeTransactionAsync(t));
            var results = await Task.WhenAll(tasks);
            stopwatch.Stop();

            // Assert
            results.Should().HaveCount(transactionCount);
            
            // Performance should scale reasonably (allowing 10ms per transaction as baseline)
            var maxExpectedTime = transactionCount * 10;
            stopwatch.ElapsedMilliseconds.Should().BeLessThan(maxExpectedTime,
                $"Processing {transactionCount} transactions should complete within {maxExpectedTime}ms");
        }
    }
}