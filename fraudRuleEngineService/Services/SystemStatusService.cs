using fraudRuleEngineService.Data;
using fraudRuleEngineService.DTOs;
using fraudRuleEngineService.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;

namespace fraudRuleEngineService.Services
{
    public class SystemStatusService : ISystemStatusService
    {
        private readonly FraudEngineDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<SystemStatusService> _logger;

        public SystemStatusService(
            FraudEngineDbContext context,
            IConfiguration configuration,
            ILogger<SystemStatusService> logger)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<SystemStatusDto> GetSystemStatusAsync()
        {
            var status = new SystemStatusDto
            {
                Environment = GetEnvironment(),
                Database = await GetDatabaseStatusAsync()
            };

            return status;
        }

        private string GetEnvironment()
        {
            // First try to get from configuration (appsettings.json)
            var environment = _configuration["Environment"];
            
            if (!string.IsNullOrEmpty(environment))
            {
                return environment;
            }

            // Fallback to ASP.NET Core environment
            var aspNetEnvironment = _configuration["ASPNETCORE_ENVIRONMENT"];
            return aspNetEnvironment ?? "Unknown";
        }

        private async Task<DatabaseStatusDto> GetDatabaseStatusAsync()
        {
            var stopwatch = Stopwatch.StartNew();
            var connectionString = _configuration.GetConnectionString("DefaultConnection") ?? "";
            
            var dbStatus = new DatabaseStatusDto
            {
                ConnectionString = MaskConnectionString(connectionString)
            };

            try
            {
                // Check if using in-memory database
                if (connectionString.Contains("InMemory") || string.IsNullOrEmpty(connectionString))
                {
                    dbStatus.IsConnected = true;
                    dbStatus.DatabaseName = "In-Memory Database";
                    dbStatus.ServerInfo = "Entity Framework In-Memory Provider";
                    dbStatus.ResponseTime = stopwatch.Elapsed;
                    return dbStatus;
                }

                // Extract connection details for additional diagnostics
                var connectionDetails = ParseConnectionString(connectionString);
                
                // Test network connectivity to host/port
                if (connectionDetails.ContainsKey("Host") && connectionDetails.ContainsKey("Port"))
                {
                    var host = connectionDetails["Host"];
                    var port = int.Parse(connectionDetails["Port"]);
                    var canPing = await TestNetworkConnectivity(host, port);
                    
                    if (!canPing)
                    {
                        dbStatus.IsConnected = false;
                        dbStatus.ErrorMessage = $"Cannot reach {host}:{port}. Check if Docker container is running and port is exposed.";
                        dbStatus.ResponseTime = stopwatch.Elapsed;
                        return dbStatus;
                    }
                }

                // Test the database connection
                var canConnect = await _context.Database.CanConnectAsync();
                dbStatus.IsConnected = canConnect;

                if (canConnect)
                {
                    // Get database information
                    using var connection = _context.Database.GetDbConnection();
                    await connection.OpenAsync();
                    
                    dbStatus.DatabaseName = connection.Database;
                    dbStatus.ServerInfo = $"{connection.DataSource} (v{connection.ServerVersion})";
                    
                    await connection.CloseAsync();
                }
                else
                {
                    dbStatus.ErrorMessage = "Database connection failed. Check connection string, database exists, and credentials are correct.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking database status");
                dbStatus.IsConnected = false;
                dbStatus.ErrorMessage = $"{ex.GetType().Name}: {ex.Message}";
                
                // Add specific Docker-related error messages
                if (ex.Message.Contains("Connection refused") || ex.Message.Contains("No connection could be made"))
                {
                    dbStatus.ErrorMessage += " (Possible Docker container not running or port not exposed)";
                }
                else if (ex.Message.Contains("timeout"))
                {
                    dbStatus.ErrorMessage += " (Connection timeout - check network or container health)";
                }
                else if (ex.Message.Contains("authentication failed"))
                {
                    dbStatus.ErrorMessage += " (Authentication failed - check username/password)";
                }
                else if (ex.Message.Contains("does not exist"))
                {
                    dbStatus.ErrorMessage += " (Database does not exist - check database name)";
                }
            }
            finally
            {
                stopwatch.Stop();
                dbStatus.ResponseTime = stopwatch.Elapsed;
            }

            return dbStatus;
        }

        private static async Task<bool> TestNetworkConnectivity(string host, int port)
        {
            try
            {
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(host, 5000);
                return reply.Status == IPStatus.Success;
            }
            catch
            {
                // If ping fails, try TCP connection test
                try
                {
                    using var client = new System.Net.Sockets.TcpClient();
                    await client.ConnectAsync(host, port);
                    return client.Connected;
                }
                catch
                {
                    return false;
                }
            }
        }

        private static Dictionary<string, string> ParseConnectionString(string connectionString)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var parts = connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries);
            
            foreach (var part in parts)
            {
                var keyValue = part.Split('=', 2);
                if (keyValue.Length == 2)
                {
                    dict[keyValue[0].Trim()] = keyValue[1].Trim();
                }
            }
            
            return dict;
        }

        private static string MaskConnectionString(string connectionString)
        {
            if (string.IsNullOrEmpty(connectionString))
                return "Not configured";

            if (connectionString.Contains("InMemory"))
                return "In-Memory Database";

            // Mask password in connection string
            var parts = connectionString.Split(';');
            var maskedParts = parts.Select(part =>
            {
                if (part.Trim().StartsWith("Password=", StringComparison.OrdinalIgnoreCase))
                {
                    return "Password=***";
                }
                return part;
            });

            return string.Join(";", maskedParts);
        }
    }
}