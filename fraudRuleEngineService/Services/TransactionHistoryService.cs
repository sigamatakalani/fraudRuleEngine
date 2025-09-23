using fraudRuleEngineService.Data;
using fraudRuleEngineService.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace fraudRuleEngineService.Services
{
    public class TransactionHistoryService : ITransactionHistoryService
    {
        private readonly FraudEngineDbContext _context;

        public TransactionHistoryService(FraudEngineDbContext context)
        {
            _context = context;
        }

        public async Task<int> GetTransactionCountAsync(string accountId, DateTime since)
        {
            return await _context.Transactions
                .Where(t => t.AccountId == accountId && t.Timestamp >= since)
                .CountAsync();
        }

        public async Task<decimal> GetTotalAmountAsync(string accountId, DateTime since)
        {
            return await _context.Transactions
                .Where(t => t.AccountId == accountId && t.Timestamp >= since)
                .SumAsync(t => t.Amount);
        }

        public async Task<int> GetDistinctMerchantCountAsync(string accountId, DateTime since)
        {
            return await _context.Transactions
                .Where(t => t.AccountId == accountId && t.Timestamp >= since)
                .Select(t => t.MerchantId)
                .Distinct()
                .CountAsync();
        }
    }
}