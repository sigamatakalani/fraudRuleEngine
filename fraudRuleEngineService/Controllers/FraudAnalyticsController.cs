using Microsoft.AspNetCore.Mvc;
using fraudRuleEngineService.DTOs;
using fraudRuleEngineService.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace fraudRuleEngineService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class FraudAnalyticsController : ControllerBase
    {
        private readonly IFraudAnalyticsService _fraudAnalyticsService;
        private readonly ILogger<FraudAnalyticsController> _logger;

        public FraudAnalyticsController(
            IFraudAnalyticsService fraudAnalyticsService,
            ILogger<FraudAnalyticsController> logger)
        {
            _fraudAnalyticsService = fraudAnalyticsService;
            _logger = logger;
        }

        /// <summary>
        /// Get a summary of fraud rule violations within a specific time frame
        /// </summary>
        /// <param name="fromDate">Start date for the analysis (format: yyyy-MM-dd or yyyy-MM-ddTHH:mm:ss)</param>
        /// <param name="toDate">End date for the analysis (format: yyyy-MM-dd or yyyy-MM-ddTHH:mm:ss)</param>
        /// <returns>Summary of fraud rule violations including statistics and breakdowns</returns>
        [HttpGet("rule-violations")]
        [ProducesResponseType(typeof(FraudRuleViolationSummaryDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<FraudRuleViolationSummaryDto>> GetFraudRuleViolationSummary(
            [FromQuery] [Required] DateTime fromDate,
            [FromQuery] [Required] DateTime toDate)
        {
            try
            {
                // Validate date range
                if (fromDate > toDate)
                {
                    return BadRequest(new { error = "fromDate cannot be greater than toDate" });
                }

                // Limit the date range to prevent excessive data retrieval (e.g., max 1 year)
                var maxDateRange = TimeSpan.FromDays(365);
                if (toDate - fromDate > maxDateRange)
                {
                    return BadRequest(new { error = $"Date range cannot exceed {maxDateRange.Days} days" });
                }

                // Ensure dates are in UTC for consistency
                var fromDateUtc = fromDate.Kind == DateTimeKind.Unspecified ? 
                    DateTime.SpecifyKind(fromDate, DateTimeKind.Utc) : fromDate.ToUniversalTime();
                var toDateUtc = toDate.Kind == DateTimeKind.Unspecified ? 
                    DateTime.SpecifyKind(toDate, DateTimeKind.Utc) : toDate.ToUniversalTime();

                _logger.LogInformation("Retrieving fraud rule violation summary from {FromDate} to {ToDate}", 
                    fromDateUtc, toDateUtc);

                var summary = await _fraudAnalyticsService.GetFraudRuleViolationSummaryAsync(fromDateUtc, toDateUtc);

                return Ok(summary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving fraud rule violation summary from {FromDate} to {ToDate}", 
                    fromDate, toDate);
                return StatusCode(500, new { error = "An error occurred while retrieving the fraud rule violation summary" });
            }
        }

        /// <summary>
        /// Get a summary of fraud rule violations for the last 30 days
        /// </summary>
        /// <returns>Summary of fraud rule violations for the last 30 days</returns>
        [HttpGet("rule-violations/last-30-days")]
        [ProducesResponseType(typeof(FraudRuleViolationSummaryDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<FraudRuleViolationSummaryDto>> GetFraudRuleViolationSummaryLast30Days()
        {
            try
            {
                var toDate = DateTime.UtcNow;
                var fromDate = toDate.AddDays(-30);

                _logger.LogInformation("Retrieving fraud rule violation summary for last 30 days");

                var summary = await _fraudAnalyticsService.GetFraudRuleViolationSummaryAsync(fromDate, toDate);

                return Ok(summary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving fraud rule violation summary for last 30 days");
                return StatusCode(500, new { error = "An error occurred while retrieving the fraud rule violation summary" });
            }
        }

        /// <summary>
        /// Get a summary of fraud rule violations for today
        /// </summary>
        /// <returns>Summary of fraud rule violations for today</returns>
        [HttpGet("rule-violations/today")]
        [ProducesResponseType(typeof(FraudRuleViolationSummaryDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<FraudRuleViolationSummaryDto>> GetFraudRuleViolationSummaryToday()
        {
            try
            {
                var today = DateTime.UtcNow.Date;
                var tomorrow = today.AddDays(1);

                _logger.LogInformation("Retrieving fraud rule violation summary for today");

                var summary = await _fraudAnalyticsService.GetFraudRuleViolationSummaryAsync(today, tomorrow);

                return Ok(summary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving fraud rule violation summary for today");
                return StatusCode(500, new { error = "An error occurred while retrieving the fraud rule violation summary" });
            }
        }
    }
}