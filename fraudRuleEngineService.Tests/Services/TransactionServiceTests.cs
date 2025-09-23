using fraudRuleEngineService.Tests.Helpers;

namespace fraudRuleEngineService.Tests.Services
{
    public class TransactionServiceTests : DatabaseTestBase
    {
        private readonly Mock<IFraudRuleEngine> _mockFraudEngine;
        private readonly Mock<ILogger<TransactionService>> _mockLogger;
        private readonly TransactionService _transactionService;

        public TransactionServiceTests()
        {
            _mockFraudEngine = new Mock<IFraudRuleEngine>();
            _mockLogger = new Mock<ILogger<TransactionService>>();
            _transactionService = new TransactionService(Context, _mockFraudEngine.Object, _mockLogger.Object);
        }

        [Fact]
        public async Task ProcessTransactionAsync_ShouldCreateTransactionAndReturnDto()
        {
            // Arrange
            var dto = TestDataHelper.CreateValidTransactionDto();
            var analysisResult = new FraudAnalysisResult
            {
                IsFraud = false,
                RiskLevel = FraudRiskLevel.Low,
                TriggeredRules = new List<string>()
            };

            _mockFraudEngine
                .Setup(x => x.AnalyzeTransactionAsync(It.IsAny<Transaction>()))
                .ReturnsAsync(analysisResult);

            // Act
            var result = await _transactionService.ProcessTransactionAsync(dto);

            // Assert
            result.Should().NotBeNull();
            result.AccountId.Should().Be(dto.AccountId);
            result.Amount.Should().Be(dto.Amount);
            result.Currency.Should().Be(dto.Currency);
            result.MerchantId.Should().Be(dto.MerchantId);
            result.TransactionType.Should().Be(dto.TransactionType);
            result.IsFlagged.Should().BeFalse();
            result.TriggeredRules.Should().BeNull();
            result.RiskLevel.Should().BeNull();

            // Verify transaction was saved to database
            var savedTransaction = await Context.Transactions.FirstOrDefaultAsync(t => t.Id == result.Id);
            savedTransaction.Should().NotBeNull();
            savedTransaction!.AccountId.Should().Be(dto.AccountId);
        }

        [Fact]
        public async Task ProcessTransactionAsync_ShouldCreateFlaggedTransactionWhenFraudDetected()
        {
            // Arrange
            var dto = TestDataHelper.CreateValidTransactionDto();
            var analysisResult = new FraudAnalysisResult
            {
                IsFraud = true,
                RiskLevel = FraudRiskLevel.High,
                TriggeredRules = new List<string> { "High Amount Transaction", "Suspicious Location" }
            };

            _mockFraudEngine
                .Setup(x => x.AnalyzeTransactionAsync(It.IsAny<Transaction>()))
                .ReturnsAsync(analysisResult);

            // Act
            var result = await _transactionService.ProcessTransactionAsync(dto);

            // Assert
            result.Should().NotBeNull();
            result.IsFlagged.Should().BeTrue();
            result.TriggeredRules.Should().BeEquivalentTo(analysisResult.TriggeredRules);
            result.RiskLevel.Should().Be(FraudRiskLevel.High.ToString());

            // Verify flagged transaction was created
            var flaggedTransaction = await Context.FlaggedTransactions
                .Include(ft => ft.Transaction)
                .FirstOrDefaultAsync(ft => ft.TransactionId == result.Id);
            
            flaggedTransaction.Should().NotBeNull();
            flaggedTransaction!.TriggeredRules.Should().BeEquivalentTo(analysisResult.TriggeredRules);
            flaggedTransaction.RiskLevel.Should().Be(FraudRiskLevel.High);
            flaggedTransaction.Status.Should().Be(FraudStatus.Pending);
        }

        [Fact]
        public async Task ProcessTransactionAsync_ShouldLogWarningWhenTransactionFlagged()
        {
            // Arrange
            var dto = TestDataHelper.CreateValidTransactionDto();
            var analysisResult = new FraudAnalysisResult
            {
                IsFraud = true,
                RiskLevel = FraudRiskLevel.Medium,
                TriggeredRules = new List<string> { "Test Rule" }
            };

            _mockFraudEngine
                .Setup(x => x.AnalyzeTransactionAsync(It.IsAny<Transaction>()))
                .ReturnsAsync(analysisResult);

            // Act
            var result = await _transactionService.ProcessTransactionAsync(dto);

            // Assert
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("flagged for fraud")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public async Task GetFlaggedTransactionsAsync_ShouldReturnAllFlaggedTransactions()
        {
            // Arrange
            await SeedTestDataAsync();

            // Act
            var result = await _transactionService.GetFlaggedTransactionsAsync();

            // Assert
            result.Should().NotBeNull();
            result.Should().HaveCount(1);
            
            var flaggedTransaction = result.First();
            flaggedTransaction.Transaction.Should().NotBeNull();
            flaggedTransaction.TriggeredRules.Should().NotBeEmpty();
            flaggedTransaction.RiskLevel.Should().NotBeNullOrEmpty();
            flaggedTransaction.Status.Should().Be(FraudStatus.Pending.ToString());
        }

        [Fact]
        public async Task GetFlaggedTransactionAsync_ShouldReturnSpecificFlaggedTransaction()
        {
            // Arrange
            await SeedTestDataAsync();
            var existingFlaggedTransaction = await Context.FlaggedTransactions.FirstAsync();

            // Act
            var result = await _transactionService.GetFlaggedTransactionAsync(existingFlaggedTransaction.Id);

            // Assert
            result.Should().NotBeNull();
            result!.Id.Should().Be(existingFlaggedTransaction.Id);
            result.Transaction.Should().NotBeNull();
            result.Transaction.Id.Should().Be(existingFlaggedTransaction.TransactionId);
        }

        [Fact]
        public async Task GetFlaggedTransactionAsync_ShouldReturnNullForNonExistentId()
        {
            // Arrange
            var nonExistentId = Guid.NewGuid();

            // Act
            var result = await _transactionService.GetFlaggedTransactionAsync(nonExistentId);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task UpdateFlaggedTransactionStatusAsync_ShouldUpdateExistingFlaggedTransaction()
        {
            // Arrange
            await SeedTestDataAsync();
            var existingFlaggedTransaction = await Context.FlaggedTransactions.FirstAsync();
            var newStatus = FraudStatus.Approved;
            var reviewNotes = "Reviewed and approved by analyst";
            var reviewedBy = "analyst@bank.com";

            // Act
            var result = await _transactionService.UpdateFlaggedTransactionStatusAsync(
                existingFlaggedTransaction.Id, newStatus, reviewNotes, reviewedBy);

            // Assert
            result.Should().BeTrue();

            // Verify updates were applied
            var updatedTransaction = await Context.FlaggedTransactions.FindAsync(existingFlaggedTransaction.Id);
            updatedTransaction.Should().NotBeNull();
            updatedTransaction!.Status.Should().Be(newStatus);
            updatedTransaction.ReviewNotes.Should().Be(reviewNotes);
            updatedTransaction.ReviewedBy.Should().Be(reviewedBy);
            updatedTransaction.ReviewedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        }

        [Fact]
        public async Task UpdateFlaggedTransactionStatusAsync_ShouldReturnFalseForNonExistentId()
        {
            // Arrange
            var nonExistentId = Guid.NewGuid();

            // Act
            var result = await _transactionService.UpdateFlaggedTransactionStatusAsync(
                nonExistentId, FraudStatus.Approved);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public async Task ProcessTransactionAsync_ShouldHandleDtoWithNullMetadata()
        {
            // Arrange
            var dto = TestDataHelper.CreateValidTransactionDto();
            dto.Metadata = null;
            
            var analysisResult = new FraudAnalysisResult
            {
                IsFraud = false,
                RiskLevel = FraudRiskLevel.Low,
                TriggeredRules = new List<string>()
            };

            _mockFraudEngine
                .Setup(x => x.AnalyzeTransactionAsync(It.IsAny<Transaction>()))
                .ReturnsAsync(analysisResult);

            // Act
            var result = await _transactionService.ProcessTransactionAsync(dto);

            // Assert
            result.Should().NotBeNull();
            result.Metadata.Should().NotBeNull();
            result.Metadata.Should().BeEmpty();
        }
    }
}