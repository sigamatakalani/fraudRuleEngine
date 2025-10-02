using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using fraudRuleEngineService.Tests.Helpers;
using fraudRuleEngineService.DTOs;
using fraudRuleEngineService.Models;
using Microsoft.EntityFrameworkCore;
using fraudRuleEngineService.Data;
using FluentAssertions;

namespace fraudRuleEngineService.Tests.Controllers
{
    public class FraudAnalyticsControllerTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;
        private readonly HttpClient _client;

        public FraudAnalyticsControllerTests(WebApplicationFactory<Program> factory)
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
                        options.UseInMemoryDatabase($"TestDb_{Guid.NewGuid()}");
                    });

                    // Configure test logging
                    services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
                });
            });

            _client = _factory.CreateClient();
        }

        [Fact]
        public async Task GetFraudRuleViolationSummary_ShouldReturnOk_WithValidDateRange()
        {
            // Arrange
            var fromDate = DateTime.UtcNow.AddDays(-7).ToString("yyyy-MM-dd");
            var toDate = DateTime.UtcNow.ToString("yyyy-MM-dd");

            // Act
            var response = await _client.GetAsync($"/api/fraudanalytics/rule-violations?fromDate={fromDate}&toDate={toDate}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<FraudRuleViolationSummaryDto>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            result.Should().NotBeNull();
            result!.FromDate.Should().BeCloseTo(DateTime.Parse(fromDate), TimeSpan.FromSeconds(1));
            result.ToDate.Should().BeCloseTo(DateTime.Parse(toDate), TimeSpan.FromSeconds(1));
        }

        [Fact]
        public async Task GetFraudRuleViolationSummary_ShouldReturnBadRequest_WhenFromDateGreaterThanToDate()
        {
            // Arrange
            var fromDate = DateTime.UtcNow.ToString("yyyy-MM-dd");
            var toDate = DateTime.UtcNow.AddDays(-7).ToString("yyyy-MM-dd");

            // Act
            var response = await _client.GetAsync($"/api/fraudanalytics/rule-violations?fromDate={fromDate}&toDate={toDate}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task GetFraudRuleViolationSummary_ShouldReturnBadRequest_WhenDateRangeExceedsLimit()
        {
            // Arrange
            var fromDate = DateTime.UtcNow.AddDays(-400).ToString("yyyy-MM-dd");
            var toDate = DateTime.UtcNow.ToString("yyyy-MM-dd");

            // Act
            var response = await _client.GetAsync($"/api/fraudanalytics/rule-violations?fromDate={fromDate}&toDate={toDate}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task GetFraudRuleViolationSummary_ShouldReturnBadRequest_WhenMissingRequiredParameters()
        {
            // Act - Missing both parameters
            var response1 = await _client.GetAsync("/api/fraudanalytics/rule-violations");
            
            // Act - Missing toDate
            var response2 = await _client.GetAsync("/api/fraudanalytics/rule-violations?fromDate=2024-01-01");
            
            // Act - Missing fromDate
            var response3 = await _client.GetAsync("/api/fraudanalytics/rule-violations?toDate=2024-01-01");

            // Assert
            response1.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            response2.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            response3.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task GetFraudRuleViolationSummaryLast30Days_ShouldReturnOk()
        {
            // Act
            var response = await _client.GetAsync("/api/fraudanalytics/rule-violations/last-30-days");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<FraudRuleViolationSummaryDto>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            result.Should().NotBeNull();
            var expectedFromDate = DateTime.UtcNow.AddDays(-30);
            result!.FromDate.Should().BeCloseTo(expectedFromDate, TimeSpan.FromMinutes(1));
        }

        [Fact]
        public async Task GetFraudRuleViolationSummaryToday_ShouldReturnOk()
        {
            // Act
            var response = await _client.GetAsync("/api/fraudanalytics/rule-violations/today");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<FraudRuleViolationSummaryDto>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            result.Should().NotBeNull();
            var expectedFromDate = DateTime.UtcNow.Date;
            result!.FromDate.Date.Should().Be(expectedFromDate);
        }

        [Fact]
        public async Task GetFraudRuleViolationSummary_ShouldAcceptDifferentDateFormats()
        {
            // Arrange - Test different date formats
            var testCases = new[]
            {
                new { FromDate = "2024-01-01", ToDate = "2024-01-07" }, // yyyy-MM-dd
                new { FromDate = "2024-01-01T00:00:00", ToDate = "2024-01-07T23:59:59" }, // yyyy-MM-ddTHH:mm:ss
                new { FromDate = "2024-01-01T00:00:00Z", ToDate = "2024-01-07T23:59:59Z" } // yyyy-MM-ddTHH:mm:ssZ
            };

            foreach (var testCase in testCases)
            {
                // Act
                var response = await _client.GetAsync($"/api/fraudanalytics/rule-violations?fromDate={testCase.FromDate}&toDate={testCase.ToDate}");

                // Assert
                response.StatusCode.Should().Be(HttpStatusCode.OK, $"Failed for fromDate={testCase.FromDate}, toDate={testCase.ToDate}");
            }
        }
    }
}