namespace fraudRuleEngineService.Tests.Helpers
{
    public abstract class DatabaseTestBase : IDisposable
    {
        protected FraudEngineDbContext Context { get; }

        protected DatabaseTestBase()
        {
            var options = new DbContextOptionsBuilder<FraudEngineDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            Context = new FraudEngineDbContext(options);
            Context.Database.EnsureCreated();
        }

        protected async Task SeedTestDataAsync()
        {
            var transaction1 = TestDataHelper.CreateValidTransaction("ACC123", 500.00m);
            var transaction2 = TestDataHelper.CreateValidTransaction("ACC456", 15000.00m);
            var transaction3 = TestDataHelper.CreateValidTransaction("ACC123", 200.00m);

            Context.Transactions.AddRange(transaction1, transaction2, transaction3);

            var flaggedTransaction = TestDataHelper.CreateFlaggedTransaction(transaction2);
            Context.FlaggedTransactions.Add(flaggedTransaction);

            await Context.SaveChangesAsync();
        }

        public void Dispose()
        {
            Context.Dispose();
        }
    }
}