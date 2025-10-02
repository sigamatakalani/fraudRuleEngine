using System.ComponentModel.DataAnnotations;

namespace fraudRuleEngineService.DTOs
{
    public class CreateTransactionDto
    {
        [Required]
        public string AccountId { get; set; } = string.Empty;
        
        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
        public decimal Amount { get; set; }
        
        [Required]
        [StringLength(3, MinimumLength = 3)]
        public string Currency { get; set; } = "ZAR";
        
        [Required]
        public string MerchantId { get; set; } = string.Empty;
        
        public string? MerchantName { get; set; }
        
        [Required]
        public string TransactionType { get; set; } = string.Empty;
        
        public string? Location { get; set; }
        
        public string? IpAddress { get; set; }
        
        public string? DeviceId { get; set; }
        
        public Dictionary<string, object>? Metadata { get; set; }
    }

    public class TransactionResponseDto
    {
        public Guid Id { get; set; }
        public string AccountId { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = string.Empty;
        public string MerchantId { get; set; } = string.Empty;
        public string? MerchantName { get; set; }
        public string TransactionType { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public string? Location { get; set; }
        public string? IpAddress { get; set; }
        public string? DeviceId { get; set; }
        public Dictionary<string, object> Metadata { get; set; } = new();
        public bool IsFlagged { get; set; }
        public List<string>? TriggeredRules { get; set; }
        public string? RiskLevel { get; set; }
    }

    public class FlaggedTransactionDto
    {
        public Guid Id { get; set; }
        public TransactionResponseDto Transaction { get; set; } = null!;
        public List<string> TriggeredRules { get; set; } = new();
        public string RiskLevel { get; set; } = string.Empty;
        public DateTime FlaggedAt { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? ReviewNotes { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewedBy { get; set; }
    }

    public class UpdateFlaggedTransactionStatusRequestDto
    {
        public string Status { get; set; } = string.Empty;
        public string? ReviewNotes { get; set; }
        public string? ReviewedBy { get; set; }
    }

    public class FraudRuleViolationSummaryDto
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int TotalViolations { get; set; }
        public List<RuleViolationSummaryDto> RuleViolations { get; set; } = new();
        public Dictionary<string, int> ViolationsByRiskLevel { get; set; } = new();
        public Dictionary<string, int> ViolationsByStatus { get; set; } = new();
        public decimal TotalAmountInvolved { get; set; }
        public int UniqueAccountsAffected { get; set; }
    }

    public class RuleViolationSummaryDto
    {
        public string RuleId { get; set; } = string.Empty;
        public string RuleName { get; set; } = string.Empty;
        public string RuleDescription { get; set; } = string.Empty;
        public int ViolationCount { get; set; }
        public string RiskLevel { get; set; } = string.Empty;
        public decimal TotalAmountInvolved { get; set; }
        public DateTime? LastViolationDate { get; set; }
        public int UniqueAccountsAffected { get; set; }
    }
}