using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using AutoHealingAgent.Collectors;
using System.Text;
using System.Text.Json;
using AutoHealingAgent.Executors;

namespace AutoHealingAgent;

// Schema to map the Python server's JSON response
public class ActionResponse
{
    public string? status { get; set; }
    public string? command { get; set; }
    public string? target { get; set; }
    public string? reason { get; set; }
}

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private static readonly HttpClient _httpClient = new HttpClient();
    private readonly string _serverUrl = "http://127.0.0.1:8000/api/metrics";

    public Worker(ILogger<Worker> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("AutoHealing agent initialized. Dual-stream monitoring (Metrics + Security Logs) is active!");

        while (!stoppingToken.IsCancellationRequested)
        {
            // 1. Process System Metrics (RAM)
            string metricsPayload = MetricsCollector.Collect();
            await SendPayloadToServerAsync(metricsPayload, stoppingToken);

            // 2. Process Security Logs (Windows Event Viewer)
            // We only attempt to read Windows Event Logs if the agent is actually running on Windows
            if (OperatingSystem.IsWindows())
            {
                string? securityPayload = LogWatcher.CollectNewSecurityEvents();
                if (securityPayload != null)
                {
                    _logger.LogWarning("Security event detected locally! Forwarding to core...");
                    await SendPayloadToServerAsync(securityPayload, stoppingToken);
                }
            }

            await Task.Delay(5000, stoppingToken);
        }
    }

    // Extracted network logic to keep the main loop clean and readable
    private async Task SendPayloadToServerAsync(string jsonPayload, CancellationToken stoppingToken)
    {
        try 
        {
            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(_serverUrl, content, stoppingToken);

            if (response.IsSuccessStatusCode)
            {
                // Read and deserialize the server's response
                var responseString = await response.Content.ReadAsStringAsync(stoppingToken);
                var action = JsonSerializer.Deserialize<ActionResponse>(responseString);

                // Check if the server ordered an intervention
                if (action?.status == "action_required")
                {
                    _logger.LogCritical("⚠️ COMMAND RECEIVED: {Command} target: {Target}. Reason: {Reason}", 
                        action.command, action.target, action.reason);
                    
                    if (action.command == "restart_process" && !string.IsNullOrEmpty(action.target))
                    {
                        // Передаємо команду виконавцю
                        ServiceManager.RestartProcess(action.target, _logger);
                    }
                }
                else 
                {
                    _logger.LogInformation("System is stable. Server response: {Status}", action?.status);
                }
            }
            else 
            {
                _logger.LogWarning("Failed to push payload. HTTP Status: {status}", response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError("Can't reach the backend. Error: {msg}", ex.Message);
        }
    }
}