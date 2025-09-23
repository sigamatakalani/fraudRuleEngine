using fraudRuleEngineService.Models;

namespace fraudRuleEngineService.DTOs
{
    public class SystemStatusDto
    {
        public string Environment { get; set; } = string.Empty;
        public DatabaseStatusDto Database { get; set; } = new();
        public DateTime CheckedAt { get; set; } = DateTime.UtcNow;
    }

    public class DatabaseStatusDto
    {
        public bool IsConnected { get; set; }
        public string ConnectionString { get; set; } = string.Empty;
        public string DatabaseName { get; set; } = string.Empty;
        public string ServerInfo { get; set; } = string.Empty;
        public string? ErrorMessage { get; set; }
        public TimeSpan ResponseTime { get; set; }
    }
}