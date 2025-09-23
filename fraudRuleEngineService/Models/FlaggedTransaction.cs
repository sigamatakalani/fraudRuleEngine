using System.ComponentModel.DataAnnotations;

namespace fraudRuleEngineService.Models
{
    public class FlaggedTransaction
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        
        [Required]
        public Transaction Transaction { get; set; } = null!;
        
        public Guid TransactionId { get; set; }
        
        [Required]
        public List<string> TriggeredRules { get; set; } = new();
        
        [Required]
        public FraudRiskLevel RiskLevel { get; set; }
        
        public DateTime FlaggedAt { get; set; } = DateTime.UtcNow;
        
        public FraudStatus Status { get; set; } = FraudStatus.Pending;
        
        public string? ReviewNotes { get; set; }
        
        public DateTime? ReviewedAt { get; set; }
        
        public string? ReviewedBy { get; set; }
    }

    public enum FraudRiskLevel
    {
        Low = 1,
        Medium = 2,
        High = 3,
        Critical = 4
    }

    public enum FraudStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2,
        UnderReview = 3
    }
}