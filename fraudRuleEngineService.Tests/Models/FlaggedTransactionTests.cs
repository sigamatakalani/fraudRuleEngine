using fraudRuleEngineService.Tests.Helpers;

namespace fraudRuleEngineService.Tests.Models
{
    public class FlaggedTransactionTests
    {
        [Fact]
        public void FlaggedTransaction_ShouldHaveDefaultValues()
        {
            // Arrange & Act
            var flaggedTransaction = new FlaggedTransaction();

            // Assert
            flaggedTransaction.Id.Should().NotBe(Guid.Empty);
            flaggedTransaction.TriggeredRules.Should().NotBeNull();
            flaggedTransaction.TriggeredRules.Should().BeEmpty();
            flaggedTransaction.FlaggedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
            flaggedTransaction.Status.Should().Be(FraudStatus.Pending);
        }

        [Fact]
        public void FlaggedTransaction_ShouldSetPropertiesCorrectly()
        {
            // Arrange
            var transaction = TestDataHelper.CreateValidTransaction();
            var expectedId = Guid.NewGuid();
            var expectedTriggeredRules = new List<string> { "Rule 1", "Rule 2" };
            var expectedFlaggedAt = DateTime.UtcNow.AddMinutes(-30);

            // Act
            var flaggedTransaction = new FlaggedTransaction
            {
                Id = expectedId,
                TransactionId = transaction.Id,
                Transaction = transaction,
                TriggeredRules = expectedTriggeredRules,
                RiskLevel = FraudRiskLevel.High,
                FlaggedAt = expectedFlaggedAt,
                Status = FraudStatus.UnderReview,
                ReviewNotes = "Suspicious pattern detected",
                ReviewedAt = DateTime.UtcNow,
                ReviewedBy = "analyst@bank.com"
            };

            // Assert
            flaggedTransaction.Id.Should().Be(expectedId);
            flaggedTransaction.TransactionId.Should().Be(transaction.Id);
            flaggedTransaction.Transaction.Should().Be(transaction);
            flaggedTransaction.TriggeredRules.Should().BeEquivalentTo(expectedTriggeredRules);
            flaggedTransaction.RiskLevel.Should().Be(FraudRiskLevel.High);
            flaggedTransaction.FlaggedAt.Should().Be(expectedFlaggedAt);
            flaggedTransaction.Status.Should().Be(FraudStatus.UnderReview);
            flaggedTransaction.ReviewNotes.Should().Be("Suspicious pattern detected");
            flaggedTransaction.ReviewedBy.Should().Be("analyst@bank.com");
        }

        [Theory]
        [InlineData(FraudRiskLevel.Low, 1)]
        [InlineData(FraudRiskLevel.Medium, 2)]
        [InlineData(FraudRiskLevel.High, 3)]
        [InlineData(FraudRiskLevel.Critical, 4)]
        public void FraudRiskLevel_ShouldHaveCorrectNumericValues(FraudRiskLevel riskLevel, int expectedValue)
        {
            // Assert
            ((int)riskLevel).Should().Be(expectedValue);
        }

        [Theory]
        [InlineData(FraudStatus.Pending, 0)]
        [InlineData(FraudStatus.Approved, 1)]
        [InlineData(FraudStatus.Rejected, 2)]
        [InlineData(FraudStatus.UnderReview, 3)]
        public void FraudStatus_ShouldHaveCorrectNumericValues(FraudStatus status, int expectedValue)
        {
            // Assert
            ((int)status).Should().Be(expectedValue);
        }
    }
}