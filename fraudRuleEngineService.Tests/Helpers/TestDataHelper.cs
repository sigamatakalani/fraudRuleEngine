using Microsoft.Extensions.Configuration;

namespace fraudRuleEngineService.Tests.Helpers
{
    public static class TestDataHelper
    {
        public static CreateTransactionDto CreateValidTransactionDto(
            string accountId = "ACC123",
            decimal amount = 100.00m,
            string currency = "ZAR",
            string merchantId = "MERCHANT001",
            string transactionType = "PURCHASE")
        {
            return new CreateTransactionDto
            {
                AccountId = accountId,
                Amount = amount,
                Currency = currency,
                MerchantId = merchantId,
                MerchantName = "Test Merchant",
                TransactionType = transactionType,
                Location = "Cape Town, ZA",
                IpAddress = "192.168.1.1",
                DeviceId = "DEVICE123",
                Metadata = new Dictionary<string, object>
                {
                    ["channel"] = "mobile",
                    ["cardType"] = "visa"
                }
            };
        }

        public static Transaction CreateValidTransaction(
            string accountId = "ACC123",
            decimal amount = 100.00m,
            string currency = "ZAR",
            string merchantId = "MERCHANT001",
            string transactionType = "PURCHASE")
        {
            return new Transaction
            {
                Id = Guid.NewGuid(),
                AccountId = accountId,
                Amount = amount,
                Currency = currency,
                MerchantId = merchantId,
                MerchantName = "Test Merchant",
                TransactionType = transactionType,
                Timestamp = DateTime.UtcNow,
                Location = "Cape Town, ZA",
                IpAddress = "192.168.1.1",
                DeviceId = "DEVICE123",
                Metadata = new Dictionary<string, object>
                {
                    ["channel"] = "mobile",
                    ["cardType"] = "visa"
                }
            };
        }

        public static FraudRuleConfiguration CreateTestFraudRules()
        {
            return new FraudRuleConfiguration
            {
                Rules = new List<FraudRule>
                {
                    new FraudRule
                    {
                        Id = Guid.NewGuid().ToString(),
                        Name = "High Amount Transaction",
                        Description = "Flag transactions over R10,000",
                        IsEnabled = true,
                        Priority = 1,
                        RiskLevel = FraudRiskLevel.High,
                        Conditions = new List<RuleCondition>
                        {
                            new RuleCondition
                            {
                                Field = "Amount",
                                Operator = ComparisonOperator.GreaterThan,
                                Value = 10000m,
                                LogicalOperator = LogicalOperator.And
                            }
                        }
                    },
                    new FraudRule
                    {
                        Id = Guid.NewGuid().ToString(),
                        Name = "Frequent Transactions",
                        Description = "Flag accounts with more than 5 transactions in 24 hours",
                        IsEnabled = true,
                        Priority = 2,
                        RiskLevel = FraudRiskLevel.Medium,
                        Conditions = new List<RuleCondition>
                        {
                            new RuleCondition
                            {
                                Field = "history.transactionCountLast24Hours",
                                Operator = ComparisonOperator.GreaterThan,
                                Value = 5,
                                LogicalOperator = LogicalOperator.And
                            }
                        }
                    },
                    new FraudRule
                    {
                        Id = Guid.NewGuid().ToString(),
                        Name = "International Transaction",
                        Description = "Flag transactions outside South Africa",
                        IsEnabled = true,
                        Priority = 3,
                        RiskLevel = FraudRiskLevel.Low,
                        Conditions = new List<RuleCondition>
                        {
                            new RuleCondition
                            {
                                Field = "Location",
                                Operator = ComparisonOperator.NotContains,
                                Value = "ZA",
                                LogicalOperator = LogicalOperator.And
                            }
                        }
                    }
                }
            };
        }

        public static FlaggedTransaction CreateFlaggedTransaction(Transaction? transaction = null)
        {
            transaction ??= CreateValidTransaction();
            
            return new FlaggedTransaction
            {
                Id = Guid.NewGuid(),
                TransactionId = transaction.Id,
                Transaction = transaction,
                TriggeredRules = new List<string> { "High Amount Transaction" },
                RiskLevel = FraudRiskLevel.High,
                FlaggedAt = DateTime.UtcNow,
                Status = FraudStatus.Pending
            };
        }
    }
}