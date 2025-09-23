using System.ComponentModel.DataAnnotations;

namespace fraudRuleEngineService.Models
{
    public class Transaction
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        
        [Required]
        public string AccountId { get; set; } = string.Empty;
        
        [Required]
        public decimal Amount { get; set; }
        
        [Required]
        public string Currency { get; set; } = "ZAR";
        
        [Required]
        public string MerchantId { get; set; } = string.Empty;
        
        public string? MerchantName { get; set; }
        
        [Required]
        public string TransactionType { get; set; } = string.Empty; // PURCHASE, WITHDRAWAL, TRANSFER
        
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        
        public string? Location { get; set; }
        
        public string? IpAddress { get; set; }
        
        public string? DeviceId { get; set; }
        
        public Dictionary<string, object> Metadata { get; set; } = new();
    }
}