using Microsoft.AspNetCore.Mvc;
using fraudRuleEngineService.DTOs;
using fraudRuleEngineService.Models;
using System.ComponentModel.DataAnnotations;
using fraudRuleEngineService.Interfaces;

namespace fraudRuleEngineService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class TransactionsController : ControllerBase
    {
        private readonly ITransactionService _transactionService;
        private readonly ILogger<TransactionsController> _logger;

        public TransactionsController(
            ITransactionService transactionService,
            ILogger<TransactionsController> logger)
        {
            _transactionService = transactionService;
            _logger = logger;
        }

        /// <summary>
        /// Process a new transaction and check for fraud
        /// </summary>
        /// <param name="dto">Transaction details</param>
        /// <returns>Processed transaction with fraud analysis results</returns>
        [HttpPost]
        [ProducesResponseType(typeof(TransactionResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<TransactionResponseDto>> ProcessTransaction([FromBody] CreateTransactionDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var result = await _transactionService.ProcessTransactionAsync(dto);
                
                if (result.IsFlagged)
                {
                    _logger.LogWarning("Transaction {TransactionId} was flagged for potential fraud", result.Id);
                }

                return CreatedAtAction(nameof(GetFlaggedTransaction), new { id = result.Id }, result);
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { error = ex.Message, details = ex.Value });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing transaction");
                return StatusCode(500, new { error = "An error occurred while processing the transaction" });
            }
        }

        /// <summary>
        /// Get all flagged transactions
        /// </summary>
        /// <returns>List of flagged transactions</returns>
        [HttpGet("flagged")]
        [ProducesResponseType(typeof(IEnumerable<FlaggedTransactionDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IEnumerable<FlaggedTransactionDto>>> GetFlaggedTransactions()
        {
            try
            {
                var flaggedTransactions = await _transactionService.GetFlaggedTransactionsAsync();
                return Ok(flaggedTransactions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving flagged transactions");
                return StatusCode(500, new { error = "An error occurred while retrieving flagged transactions" });
            }
        }

        /// <summary>
        /// Get a specific flagged transaction by ID
        /// </summary>
        /// <param name="id">Flagged transaction ID</param>
        /// <returns>Flagged transaction details</returns>
        [HttpGet("flagged/{id:guid}")]
        [ProducesResponseType(typeof(FlaggedTransactionDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<FlaggedTransactionDto>> GetFlaggedTransaction(Guid id)
        {
            try
            {
                var flaggedTransaction = await _transactionService.GetFlaggedTransactionAsync(id);

                if (flaggedTransaction == null)
                {
                    return NotFound(new { error = $"Flagged transaction with ID {id} not found" });
                }

                return Ok(flaggedTransaction);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving flagged transaction {TransactionId}", id);
                return StatusCode(500, new { error = "An error occurred while retrieving the flagged transaction" });
            }
        }

        /// <summary>
        /// Update the status of a flagged transaction
        /// </summary>
        /// <param name="id">Flagged transaction ID</param>
        /// <param name="request">Status update request</param>
        /// <returns>Success status</returns>
        [HttpPatch("flagged/{id:guid}/status")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdateFlaggedTransactionStatus(Guid id, [FromBody] UpdateFlaggedTransactionStatusRequestDto request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                if (!Enum.TryParse<FraudStatus>(request.Status, true, out var status))
                {
                    return BadRequest(new { error = "Invalid status value" });
                }

                var success = await _transactionService.UpdateFlaggedTransactionStatusAsync(
                    id, status, request.ReviewNotes, request.ReviewedBy);

                if (!success)
                {
                    return NotFound(new { error = $"Flagged transaction with ID {id} not found" });
                }

                return Ok(new { message = "Status updated successfully" });
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, "Error updating status for flagged transaction {TransactionId}", id);
                return StatusCode(500, new { error = "An error occurred while updating the flagged transaction status" });
            }
        }
    }


}