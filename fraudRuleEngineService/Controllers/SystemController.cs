using fraudRuleEngineService.DTOs;
using fraudRuleEngineService.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace fraudRuleEngineService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class SystemController : ControllerBase
    {
        private readonly ISystemStatusService _systemStatusService;
        private readonly ILogger<SystemController> _logger;

        public SystemController(
            ISystemStatusService systemStatusService,
            ILogger<SystemController> logger)
        {
            _systemStatusService = systemStatusService;
            _logger = logger;
        }

        /// <summary>
        /// Get system status including environment and database connectivity
        /// </summary>
        /// <returns>System status information</returns>
        [HttpGet("status")]
        [ProducesResponseType(typeof(SystemStatusDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<SystemStatusDto>> GetSystemStatus()
        {
            try
            {
                var status = await _systemStatusService.GetSystemStatusAsync();
                return Ok(status);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving system status");
                return StatusCode(500, new { error = "An error occurred while retrieving system status" });
            }
        }

        /// <summary>
        /// Get system status page (HTML view)
        /// </summary>
        /// <returns>HTML page showing system status</returns>
        [HttpGet("")]
        [Produces("text/html")]
        public async Task<IActionResult> GetSystemStatusPage()
        {
            try
            {
                var status = await _systemStatusService.GetSystemStatusAsync();
                var html = GenerateStatusHtml(status);
                return Content(html, "text/html");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating system status page");
                var errorHtml = GenerateErrorHtml(ex.Message);
                return Content(errorHtml, "text/html");
            }
        }

        private static string GenerateStatusHtml(SystemStatusDto status)
        {
            var dbStatusColor = status.Database.IsConnected ? "#28a745" : "#dc3545";
            var dbStatusIcon = status.Database.IsConnected ? "✅" : "❌";
            var dbStatusText = status.Database.IsConnected ? "Connected" : "Disconnected";

            return $@"
<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Fraud Rule Engine - System Status</title>
    <style>
        body {{
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            margin: 0;
            padding: 20px;
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            min-height: 100vh;
            color: #333;
        }}
        .container {{
            max-width: 800px;
            margin: 0 auto;
            background: white;
            border-radius: 15px;
            box-shadow: 0 10px 30px rgba(0,0,0,0.2);
            overflow: hidden;
        }}
        .header {{
            background: linear-gradient(135deg, #2c3e50 0%, #34495e 100%);
            color: white;
            padding: 30px;
            text-align: center;
        }}
        .header h1 {{
            margin: 0;
            font-size: 2.5em;
            font-weight: 300;
        }}
        .header p {{
            margin: 10px 0 0 0;
            opacity: 0.8;
            font-size: 1.1em;
        }}
        .content {{
            padding: 30px;
        }}
        .status-card {{
            border: 1px solid #e0e0e0;
            border-radius: 10px;
            padding: 25px;
            margin-bottom: 20px;
            transition: transform 0.2s ease;
        }}
        .status-card:hover {{
            transform: translateY(-2px);
            box-shadow: 0 5px 15px rgba(0,0,0,0.1);
        }}
        .status-title {{
            font-size: 1.4em;
            font-weight: 600;
            margin-bottom: 15px;
            color: #2c3e50;
        }}
        .status-item {{
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding: 10px 0;
            border-bottom: 1px solid #f0f0f0;
        }}
        .status-item:last-child {{
            border-bottom: none;
        }}
        .status-label {{
            font-weight: 500;
            color: #555;
        }}
        .status-value {{
            font-weight: 600;
        }}
        .environment {{
            background: linear-gradient(135deg, #3498db, #2980b9);
            color: white;
            padding: 8px 16px;
            border-radius: 20px;
            font-size: 0.9em;
            font-weight: 600;
        }}
        .db-status {{
            display: flex;
            align-items: center;
            gap: 8px;
            color: {dbStatusColor};
            font-weight: 600;
        }}
        .timestamp {{
            text-align: center;
            color: #666;
            font-size: 0.9em;
            margin-top: 20px;
            padding-top: 20px;
            border-top: 1px solid #e0e0e0;
        }}
        .error {{
            background: #ffe6e6;
            color: #d63031;
            padding: 10px;
            border-radius: 5px;
            margin-top: 10px;
            font-size: 0.9em;
        }}
        .response-time {{
            color: #666;
            font-size: 0.9em;
        }}
        @media (max-width: 600px) {{
            .container {{ margin: 10px; }}
            .header {{ padding: 20px; }}
            .header h1 {{ font-size: 2em; }}
            .content {{ padding: 20px; }}
            .status-item {{ flex-direction: column; align-items: flex-start; gap: 5px; }}
        }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>🛡️ Fraud Rule Engine</h1>
            <p>System Status Dashboard</p>
        </div>
        <div class=""content"">
            <div class=""status-card"">
                <div class=""status-title"">🌍 Environment Information</div>
                <div class=""status-item"">
                    <span class=""status-label"">Current Environment:</span>
                    <span class=""environment"">{status.Environment}</span>
                </div>
            </div>

            <div class=""status-card"">
                <div class=""status-title"">🗄️ Database Status</div>
                <div class=""status-item"">
                    <span class=""status-label"">Connection Status:</span>
                    <span class=""db-status"">{dbStatusIcon} {dbStatusText}</span>
                </div>
                <div class=""status-item"">
                    <span class=""status-label"">Database Name:</span>
                    <span class=""status-value"">{status.Database.DatabaseName}</span>
                </div>
                <div class=""status-item"">
                    <span class=""status-label"">Server Info:</span>
                    <span class=""status-value"">{status.Database.ServerInfo}</span>
                </div>
                <div class=""status-item"">
                    <span class=""status-label"">Connection String:</span>
                    <span class=""status-value"">{status.Database.ConnectionString}</span>
                </div>
                <div class=""status-item"">
                    <span class=""status-label"">Response Time:</span>
                    <span class=""response-time"">{status.Database.ResponseTime.TotalMilliseconds:F0}ms</span>
                </div>
                {(status.Database.ErrorMessage != null ? $@"
                <div class=""error"">
                    <strong>Error:</strong> {status.Database.ErrorMessage}
                </div>" : "")}
            </div>

            <div class=""timestamp"">
                Last checked: {status.CheckedAt:yyyy-MM-dd HH:mm:ss UTC}
            </div>
        </div>
    </div>

    <script>
        // Auto-refresh every 30 seconds
        setTimeout(() => {{
            window.location.reload();
        }}, 30000);
    </script>
</body>
</html>";
        }

        private static string GenerateErrorHtml(string errorMessage)
        {
            return $@"
<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>Fraud Rule Engine - Error</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 40px; background: #f5f5f5; }}
        .error-container {{ background: white; padding: 30px; border-radius: 10px; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
        .error {{ color: #d63031; background: #ffe6e6; padding: 15px; border-radius: 5px; }}
    </style>
</head>
<body>
    <div class=""error-container"">
        <h1>❌ System Status Error</h1>
        <div class=""error"">
            <strong>Error:</strong> {errorMessage}
        </div>
        <p><a href=""/api/system"">← Try again</a></p>
    </div>
</body>
</html>";
        }
    }
}