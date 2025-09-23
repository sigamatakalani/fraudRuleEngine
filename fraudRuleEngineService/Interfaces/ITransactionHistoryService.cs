namespace fraudRuleEngineService.Interfaces
{
    public interface ITransactionHistoryService
    {
        Task<int> GetTransactionCountAsync(string accountId, DateTime since);
        Task<decimal> GetTotalAmountAsync(string accountId, DateTime since);
        Task<int> GetDistinctMerchantCountAsync(string accountId, DateTime since);
    }
}