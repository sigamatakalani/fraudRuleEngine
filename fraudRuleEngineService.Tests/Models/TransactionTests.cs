using fraudRuleEngineService.Tests.Helpers;

namespace fraudRuleEngineService.Tests.Models
{
    public class TransactionTests
    {
        [Fact]
        public void Transaction_ShouldHaveDefaultValues()
        {
            // Arrange & Act
            var transaction = new Transaction();

            // Assert
            transaction.Id.Should().NotBe(Guid.Empty);
            transaction.Currency.Should().Be("ZAR");
            transaction.Timestamp.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
            transaction.Metadata.Should().NotBeNull();
            transaction.Metadata.Should().BeEmpty();
        }

        [Fact]
        public void Transaction_ShouldSetPropertiesCorrectly()
        {
            // Arrange
            var expectedId = Guid.NewGuid();
            var expectedTimestamp = DateTime.UtcNow.AddMinutes(-10);
            var expectedMetadata = new Dictionary<string, object> { ["test"] = "value" };

            // Act
            var transaction = new Transaction
            {
                Id = expectedId,
                AccountId = "ACC123",
                Amount = 100.50m,
                Currency = "ZAR",
                MerchantId = "MERCHANT001",
                MerchantName = "Test Merchant",
                TransactionType = "PURCHASE",
                Timestamp = expectedTimestamp,
                Location = "New York, US",
                IpAddress = "192.168.1.100",
                DeviceId = "DEVICE456",
                Metadata = expectedMetadata
            };

            // Assert
            transaction.Id.Should().Be(expectedId);
            transaction.AccountId.Should().Be("ACC123");
            transaction.Amount.Should().Be(100.50m);
            transaction.Currency.Should().Be("ZAR");
            transaction.MerchantId.Should().Be("MERCHANT001");
            transaction.MerchantName.Should().Be("Test Merchant");
            transaction.TransactionType.Should().Be("PURCHASE");
            transaction.Timestamp.Should().Be(expectedTimestamp);
            transaction.Location.Should().Be("New York, US");
            transaction.IpAddress.Should().Be("192.168.1.100");
            transaction.DeviceId.Should().Be("DEVICE456");
            transaction.Metadata.Should().BeEquivalentTo(expectedMetadata);
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void Transaction_ShouldAllowEmptyOrNullOptionalFields(string? value)
        {
            // Arrange & Act
            var transaction = new Transaction
            {
                AccountId = "ACC123",
                Amount = 100m,
                MerchantId = "MERCHANT001",
                TransactionType = "PURCHASE",
                MerchantName = value,
                Location = value,
                IpAddress = value,
                DeviceId = value
            };

            // Assert
            transaction.MerchantName.Should().Be(value);
            transaction.Location.Should().Be(value);
            transaction.IpAddress.Should().Be(value);
            transaction.DeviceId.Should().Be(value);
        }
    }
}