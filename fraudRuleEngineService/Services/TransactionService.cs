using fraudRuleEngineService.Data;
using fraudRuleEngineService.DTOs;
using fraudRuleEngineService.Interfaces;
using fraudRuleEngineService.Models;
using Microsoft.EntityFrameworkCore;

namespace fraudRuleEngineService.Services
{
    public class TransactionService : ITransactionService
    {
        private readonly FraudEngineDbContext _context;
        private readonly IFraudRuleEngine _fraudEngine;
        private readonly ILogger<TransactionService> _logger;

        public TransactionService(
            FraudEngineDbContext context,
            IFraudRuleEngine fraudEngine,
            ILogger<TransactionService> logger)
        {
            _context = context;
            _fraudEngine = fraudEngine;
            _logger = logger;
        }

        public async Task<TransactionResponseDto> ProcessTransactionAsync(CreateTransactionDto dto)
        {
            var transaction = new Transaction
            {
                AccountId = dto.AccountId,
                Amount = dto.Amount,
                Currency = dto.Currency,
                MerchantId = dto.MerchantId,
                MerchantName = dto.MerchantName,
                TransactionType = dto.TransactionType,
                Location = dto.Location,
                IpAddress = dto.IpAddress,
                DeviceId = dto.DeviceId,
                Metadata = dto.Metadata ?? new Dictionary<string, object>()
            };

            _context.Transactions.Add(transaction);
            await _context.SaveChangesAsync();

            // Analyze for fraud
            var analysisResult = await _fraudEngine.AnalyzeTransactionAsync(transaction);

            FlaggedTransaction? flaggedTransaction = null;
            if (analysisResult.IsFraud)
            {
                flaggedTransaction = new FlaggedTransaction
                {
                    Transaction = transaction,
                    TransactionId = transaction.Id,
                    TriggeredRules = analysisResult.TriggeredRules,
                    RiskLevel = analysisResult.RiskLevel
                };

                _context.FlaggedTransactions.Add(flaggedTransaction);
                await _context.SaveChangesAsync();

                _logger.LogWarning("Transaction {TransactionId} flagged for fraud. Risk Level: {RiskLevel}, Rules: {Rules}",
                    transaction.Id, analysisResult.RiskLevel, string.Join(", ", analysisResult.TriggeredRules));
            }

            return new TransactionResponseDto
            {
                Id = transaction.Id,
                AccountId = transaction.AccountId,
                Amount = transaction.Amount,
                Currency = transaction.Currency,
                MerchantId = transaction.MerchantId,
                MerchantName = transaction.MerchantName,
                TransactionType = transaction.TransactionType,
                Timestamp = transaction.Timestamp,
                Location = transaction.Location,
                IpAddress = transaction.IpAddress,
                DeviceId = transaction.DeviceId,
                Metadata = transaction.Metadata,
                IsFlagged = analysisResult.IsFraud,
                TriggeredRules = analysisResult.IsFraud ? analysisResult.TriggeredRules : null,
                RiskLevel = analysisResult.IsFraud ? analysisResult.RiskLevel.ToString() : null
            };
        }

        public async Task<IEnumerable<FlaggedTransactionDto>> GetFlaggedTransactionsAsync()
        {
            var flaggedTransactions = await _context.FlaggedTransactions
                .Include(ft => ft.Transaction)
                .OrderByDescending(ft => ft.FlaggedAt)
                .ToListAsync();

            return flaggedTransactions.Select(MapToDto);
        }

        public async Task<FlaggedTransactionDto?> GetFlaggedTransactionAsync(Guid id)
        {
            var flaggedTransaction = await _context.FlaggedTransactions
                .Include(ft => ft.Transaction)
                .FirstOrDefaultAsync(ft => ft.Id == id);

            return flaggedTransaction != null ? MapToDto(flaggedTransaction) : null;
        }

        public async Task<bool> UpdateFlaggedTransactionStatusAsync(Guid id, FraudStatus status, string? reviewNotes = null, string? reviewedBy = null)
        {
            var flaggedTransaction = await _context.FlaggedTransactions.FindAsync(id);
            if (flaggedTransaction == null) return false;

            flaggedTransaction.Status = status;
            flaggedTransaction.ReviewNotes = reviewNotes;
            flaggedTransaction.ReviewedBy = reviewedBy;
            flaggedTransaction.ReviewedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        private static FlaggedTransactionDto MapToDto(FlaggedTransaction flaggedTransaction)
        {
            return new FlaggedTransactionDto
            {
                Id = flaggedTransaction.Id,
                Transaction = new TransactionResponseDto
                {
                    Id = flaggedTransaction.Transaction.Id,
                    AccountId = flaggedTransaction.Transaction.AccountId,
                    Amount = flaggedTransaction.Transaction.Amount,
                    Currency = flaggedTransaction.Transaction.Currency,
                    MerchantId = flaggedTransaction.Transaction.MerchantId,
                    MerchantName = flaggedTransaction.Transaction.MerchantName,
                    TransactionType = flaggedTransaction.Transaction.TransactionType,
                    Timestamp = flaggedTransaction.Transaction.Timestamp,
                    Location = flaggedTransaction.Transaction.Location,
                    IpAddress = flaggedTransaction.Transaction.IpAddress,
                    DeviceId = flaggedTransaction.Transaction.DeviceId,
                    Metadata = flaggedTransaction.Transaction.Metadata
                },
                TriggeredRules = flaggedTransaction.TriggeredRules,
                RiskLevel = flaggedTransaction.RiskLevel.ToString(),
                FlaggedAt = flaggedTransaction.FlaggedAt,
                Status = flaggedTransaction.Status.ToString(),
                ReviewNotes = flaggedTransaction.ReviewNotes,
                ReviewedAt = flaggedTransaction.ReviewedAt,
                ReviewedBy = flaggedTransaction.ReviewedBy
            };
        }
    }
}