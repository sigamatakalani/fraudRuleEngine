using System.ComponentModel.DataAnnotations;
using fraudRuleEngineService.Tests.Helpers;

namespace fraudRuleEngineService.Tests.DTOs
{
    public class CreateTransactionDtoTests
    {
        [Fact]
        public void CreateTransactionDto_ShouldHaveDefaultValues()
        {
            // Arrange & Act
            var dto = new CreateTransactionDto();

            // Assert
            dto.Currency.Should().Be("ZAR");
            dto.AccountId.Should().Be(string.Empty);
            dto.MerchantId.Should().Be(string.Empty);
            dto.TransactionType.Should().Be(string.Empty);
        }

        [Fact]
        public void CreateTransactionDto_ShouldSetPropertiesCorrectly()
        {
            // Arrange
            var expectedMetadata = new Dictionary<string, object> { ["channel"] = "mobile" };

            // Act
            var dto = new CreateTransactionDto
            {
                AccountId = "ACC123",
                Amount = 250.75m,
                Currency = "ZAR",
                MerchantId = "MERCHANT002",
                MerchantName = "Test Store",
                TransactionType = "WITHDRAWAL",
                Location = "Johannesburg, ZA",
                IpAddress = "10.0.0.1",
                DeviceId = "MOBILE123",
                Metadata = expectedMetadata
            };

            // Assert
            dto.AccountId.Should().Be("ACC123");
            dto.Amount.Should().Be(250.75m);
            dto.Currency.Should().Be("ZAR");
            dto.MerchantId.Should().Be("MERCHANT002");
            dto.MerchantName.Should().Be("Test Store");
            dto.TransactionType.Should().Be("WITHDRAWAL");
            dto.Location.Should().Be("Johannesburg, ZA");
            dto.IpAddress.Should().Be("10.0.0.1");
            dto.DeviceId.Should().Be("MOBILE123");
            dto.Metadata.Should().BeEquivalentTo(expectedMetadata);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-100.50)]
        public void CreateTransactionDto_ShouldFailValidationForInvalidAmount(decimal amount)
        {
            // Arrange
            var dto = TestDataHelper.CreateValidTransactionDto();
            dto.Amount = amount;

            // Act
            var validationResults = ValidateModel(dto);

            // Assert
            validationResults.Should().Contain(vr => vr.MemberNames.Contains("Amount"));
        }

        [Theory]
        [InlineData("")]
        [InlineData("A")]
        [InlineData("AB")]
        [InlineData("ABCD")]
        public void CreateTransactionDto_ShouldFailValidationForInvalidCurrency(string currency)
        {
            // Arrange
            var dto = TestDataHelper.CreateValidTransactionDto();
            dto.Currency = currency;

            // Act
            var validationResults = ValidateModel(dto);

            // Assert
            validationResults.Should().Contain(vr => vr.MemberNames.Contains("Currency"));
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void CreateTransactionDto_ShouldFailValidationForMissingRequiredFields(string? value)
        {
            // Arrange
            var dto = new CreateTransactionDto
            {
                AccountId = value!,
                Amount = 100m,
                Currency = value!,
                MerchantId = value!,
                TransactionType = value!
            };

            // Act
            var validationResults = ValidateModel(dto);

            // Assert
            validationResults.Should().NotBeEmpty();
            validationResults.Should().Contain(vr => vr.MemberNames.Contains("AccountId"));
            validationResults.Should().Contain(vr => vr.MemberNames.Contains("Currency"));
            validationResults.Should().Contain(vr => vr.MemberNames.Contains("MerchantId"));
            validationResults.Should().Contain(vr => vr.MemberNames.Contains("TransactionType"));
        }

        [Fact]
        public void CreateTransactionDto_ShouldPassValidationForValidDto()
        {
            // Arrange
            var dto = TestDataHelper.CreateValidTransactionDto();

            // Act
            var validationResults = ValidateModel(dto);

            // Assert
            validationResults.Should().BeEmpty();
        }

        private static IList<ValidationResult> ValidateModel(object model)
        {
            var validationResults = new List<ValidationResult>();
            var validationContext = new ValidationContext(model, null, null);
            Validator.TryValidateObject(model, validationContext, validationResults, true);
            return validationResults;
        }
    }
}