using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using fraudRuleEngineService.Tests.Helpers;

namespace fraudRuleEngineService.Tests.Controllers
{
    public class TransactionsControllerTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;
        private readonly HttpClient _client;

        public TransactionsControllerTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    // Replace the default DbContext with in-memory database for testing
                    var descriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<FraudEngineDbContext>));
                    
                    if (descriptor != null)
                    {
                        services.Remove(descriptor);
                    }

                    services.AddDbContext<FraudEngineDbContext>(options =>
                    {
                        options.UseInMemoryDatabase("TestDb");
                    });

                    // Configure test logging
                    services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
                });
            });

            _client = _factory.CreateClient();
        }

        [Fact]
        public async Task ProcessTransaction_ShouldReturnCreatedResult_ForValidTransaction()
        {
            // Arrange
            var dto = TestDataHelper.CreateValidTransactionDto();

            // Act
            var response = await _client.PostAsJsonAsync("/api/transactions", dto);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Created);
            
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<TransactionResponseDto>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            result.Should().NotBeNull();
            result!.AccountId.Should().Be(dto.AccountId);
            result.Amount.Should().Be(dto.Amount);
            result.Currency.Should().Be(dto.Currency);
            result.MerchantId.Should().Be(dto.MerchantId);
            result.TransactionType.Should().Be(dto.TransactionType);
        }

        [Fact]
        public async Task ProcessTransaction_ShouldReturnBadRequest_ForInvalidTransaction()
        {
            // Arrange
            var invalidDto = new CreateTransactionDto
            {
                AccountId = "", // Missing required field
                Amount = -100m, // Invalid amount
                Currency = "A", // Invalid currency length
                MerchantId = "",
                TransactionType = ""
            };

            // Act
            var response = await _client.PostAsJsonAsync("/api/transactions", invalidDto);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task ProcessTransaction_ShouldFlagHighAmountTransaction()
        {
            // Arrange
            var highAmountDto = TestDataHelper.CreateValidTransactionDto(amount: 15000m);

            // Act
            var response = await _client.PostAsJsonAsync("/api/transactions", highAmountDto);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Created);
            
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<TransactionResponseDto>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            result.Should().NotBeNull();
            result!.IsFlagged.Should().BeTrue();
            result.TriggeredRules.Should().NotBeNullOrEmpty();
            result.RiskLevel.Should().NotBeNullOrEmpty();
        }

        [Fact]
        public async Task GetFlaggedTransactions_ShouldReturnOkResult()
        {
            // Arrange
            // First create a flagged transaction
            var highAmountDto = TestDataHelper.CreateValidTransactionDto(amount: 20000m);
            await _client.PostAsJsonAsync("/api/transactions", highAmountDto);

            // Act
            var response = await _client.GetAsync("/api/transactions/flagged");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            
            var content = await response.Content.ReadAsStringAsync();
            var results = JsonSerializer.Deserialize<List<FlaggedTransactionDto>>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            results.Should().NotBeNull();
            results.Should().NotBeEmpty();
        }

        [Fact]
        public async Task ProcessTransaction_ShouldHandleNullOptionalFields()
        {
            // Arrange
            var dto = new CreateTransactionDto
            {
                AccountId = "ACC123",
                Amount = 100m,
                Currency = "ZAR",
                MerchantId = "MERCHANT001",
                TransactionType = "PURCHASE",
                // All optional fields are null
                MerchantName = null,
                Location = null,
                IpAddress = null,
                DeviceId = null,
                Metadata = null
            };

            // Act
            var response = await _client.PostAsJsonAsync("/api/transactions", dto);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Created);
            
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<TransactionResponseDto>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            result.Should().NotBeNull();
            result!.AccountId.Should().Be(dto.AccountId);
            result.Metadata.Should().NotBeNull();
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task ProcessTransaction_ShouldReturnBadRequest_ForEmptyAccountId(string accountId)
        {
            // Arrange
            var dto = TestDataHelper.CreateValidTransactionDto();
            dto.AccountId = accountId;

            // Act
            var response = await _client.PostAsJsonAsync("/api/transactions", dto);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-100.50)]
        public async Task ProcessTransaction_ShouldReturnBadRequest_ForInvalidAmount(decimal amount)
        {
            // Arrange
            var dto = TestDataHelper.CreateValidTransactionDto();
            dto.Amount = amount;

            // Act
            var response = await _client.PostAsJsonAsync("/api/transactions", dto);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Theory]
        [InlineData("")]
        [InlineData("A")]
        [InlineData("AB")]
        [InlineData("ABCD")]
        public async Task ProcessTransaction_ShouldReturnBadRequest_ForInvalidCurrency(string currency)
        {
            // Arrange
            var dto = TestDataHelper.CreateValidTransactionDto();
            dto.Currency = currency;

            // Act
            var response = await _client.PostAsJsonAsync("/api/transactions", dto);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task GetFlaggedTransactions_ShouldReturnEmptyArray_WhenNoFlaggedTransactions()
        {
            // Act
            var response = await _client.GetAsync("/api/transactions/flagged");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            
            var content = await response.Content.ReadAsStringAsync();
            var results = JsonSerializer.Deserialize<List<FlaggedTransactionDto>>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            results.Should().NotBeNull();
            results.Should().BeEmpty();
        }

        [Fact]
        public async Task Swagger_ShouldBeAccessible()
        {
            // Act
            var response = await _client.GetAsync("/swagger");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Health_ShouldReturnHealthy()
        {
            // Act
            var response = await _client.GetAsync("/health");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            
            var content = await response.Content.ReadAsStringAsync();
            content.Should().Contain("Healthy");
        }
    }
}