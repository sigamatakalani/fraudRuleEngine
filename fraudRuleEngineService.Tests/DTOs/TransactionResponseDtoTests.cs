using fraudRuleEngineService.Tests.Helpers;

namespace fraudRuleEngineService.Tests.DTOs
{
    public class TransactionResponseDtoTests
    {
        [Fact]
        public void TransactionResponseDto_ShouldSetPropertiesCorrectly()
        {
            // Arrange
            var expectedId = Guid.NewGuid();
            var expectedTimestamp = DateTime.UtcNow;
            var expectedMetadata = new Dictionary<string, object> { ["test"] = "value" };
            var expectedTriggeredRules = new List<string> { "Rule1", "Rule2" };

            // Act
            var dto = new TransactionResponseDto
            {
                Id = expectedId,
                AccountId = "ACC123",
                Amount = 150.75m,
                Currency = "ZAR",
                MerchantId = "MERCHANT001",
                MerchantName = "Test Merchant",
                TransactionType = "PURCHASE",
                Timestamp = expectedTimestamp,
                Location = "Cape Town, ZA",
                IpAddress = "192.168.1.1",
                DeviceId = "DEVICE123",
                Metadata = expectedMetadata,
                IsFlagged = true,
                TriggeredRules = expectedTriggeredRules,
                RiskLevel = "High"
            };

            // Assert
            dto.Id.Should().Be(expectedId);
            dto.AccountId.Should().Be("ACC123");
            dto.Amount.Should().Be(150.75m);
            dto.Currency.Should().Be("ZAR");
            dto.MerchantId.Should().Be("MERCHANT001");
            dto.MerchantName.Should().Be("Test Merchant");
            dto.TransactionType.Should().Be("PURCHASE");
            dto.Timestamp.Should().Be(expectedTimestamp);
            dto.Location.Should().Be("Cape Town, ZA");
            dto.IpAddress.Should().Be("192.168.1.1");
            dto.DeviceId.Should().Be("DEVICE123");
            dto.Metadata.Should().BeEquivalentTo(expectedMetadata);
            dto.IsFlagged.Should().BeTrue();
            dto.TriggeredRules.Should().BeEquivalentTo(expectedTriggeredRules);
            dto.RiskLevel.Should().Be("High");
        }

        [Fact]
        public void TransactionResponseDto_ShouldHaveDefaultValues()
        {
            // Arrange & Act
            var dto = new TransactionResponseDto();

            // Assert
            dto.AccountId.Should().Be(string.Empty);
            dto.Currency.Should().Be(string.Empty);
            dto.MerchantId.Should().Be(string.Empty);
            dto.TransactionType.Should().Be(string.Empty);
            dto.Metadata.Should().NotBeNull();
            dto.Metadata.Should().BeEmpty();
            dto.IsFlagged.Should().BeFalse();
        }

        [Fact]
        public void FlaggedTransactionDto_ShouldSetPropertiesCorrectly()
        {
            // Arrange
            var transaction = TestDataHelper.CreateValidTransaction();
            var transactionDto = new TransactionResponseDto
            {
                Id = transaction.Id,
                AccountId = transaction.AccountId,
                Amount = transaction.Amount,
                Currency = transaction.Currency
            };
            
            var expectedId = Guid.NewGuid();
            var expectedTriggeredRules = new List<string> { "High Amount", "Location Risk" };
            var expectedFlaggedAt = DateTime.UtcNow.AddMinutes(-15);
            var expectedReviewedAt = DateTime.UtcNow;

            // Act
            var dto = new FlaggedTransactionDto
            {
                Id = expectedId,
                Transaction = transactionDto,
                TriggeredRules = expectedTriggeredRules,
                RiskLevel = "Critical",
                FlaggedAt = expectedFlaggedAt,
                Status = "UnderReview",
                ReviewNotes = "Needs manual verification",
                ReviewedAt = expectedReviewedAt,
                ReviewedBy = "senior.analyst@bank.com"
            };

            // Assert
            dto.Id.Should().Be(expectedId);
            dto.Transaction.Should().Be(transactionDto);
            dto.TriggeredRules.Should().BeEquivalentTo(expectedTriggeredRules);
            dto.RiskLevel.Should().Be("Critical");
            dto.FlaggedAt.Should().Be(expectedFlaggedAt);
            dto.Status.Should().Be("UnderReview");
            dto.ReviewNotes.Should().Be("Needs manual verification");
            dto.ReviewedAt.Should().Be(expectedReviewedAt);
            dto.ReviewedBy.Should().Be("senior.analyst@bank.com");
        }

        [Fact]
        public void FlaggedTransactionDto_ShouldHaveDefaultValues()
        {
            // Arrange & Act
            var dto = new FlaggedTransactionDto();

            // Assert
            dto.TriggeredRules.Should().NotBeNull();
            dto.TriggeredRules.Should().BeEmpty();
            dto.RiskLevel.Should().Be(string.Empty);
            dto.Status.Should().Be(string.Empty);
        }

        [Fact]
        public void UpdateFlaggedTransactionStatusRequestDto_ShouldSetPropertiesCorrectly()
        {
            // Arrange & Act
            var dto = new UpdateFlaggedTransactionStatusRequestDto
            {
                Status = "Approved",
                ReviewNotes = "Transaction verified as legitimate",
                ReviewedBy = "fraud.analyst@bank.com"
            };

            // Assert
            dto.Status.Should().Be("Approved");
            dto.ReviewNotes.Should().Be("Transaction verified as legitimate");
            dto.ReviewedBy.Should().Be("fraud.analyst@bank.com");
        }

        [Fact]
        public void UpdateFlaggedTransactionStatusRequestDto_ShouldHaveDefaultValues()
        {
            // Arrange & Act
            var dto = new UpdateFlaggedTransactionStatusRequestDto();

            // Assert
            dto.Status.Should().Be(string.Empty);
            dto.ReviewNotes.Should().BeNull();
            dto.ReviewedBy.Should().BeNull();
        }
    }
}