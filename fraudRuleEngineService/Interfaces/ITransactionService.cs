using fraudRuleEngineService.DTOs;
using fraudRuleEngineService.Models;

namespace fraudRuleEngineService.Interfaces
{
    public interface ITransactionService
    {
        Task<TransactionResponseDto> ProcessTransactionAsync(CreateTransactionDto dto);
        Task<IEnumerable<FlaggedTransactionDto>> GetFlaggedTransactionsAsync();
        Task<FlaggedTransactionDto?> GetFlaggedTransactionAsync(Guid id);
        Task<bool> UpdateFlaggedTransactionStatusAsync(Guid id, FraudStatus status, string? reviewNotes = null, string? reviewedBy = null);
    }
}