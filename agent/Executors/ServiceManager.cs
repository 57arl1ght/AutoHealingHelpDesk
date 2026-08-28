using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace AutoHealingAgent.Executors;

public class ServiceManager
{
    // A simple security measure to prevent the server from killing critical OS processes
    private static readonly string[] AllowedProcesses = { "AutoHealingAgent", "notepad", "w3wp" };

    public static void RestartProcess(string targetProcess, ILogger logger)
    {
        if (!AllowedProcesses.Contains(targetProcess))
        {
            logger.LogWarning("SECURITY ALERT: Server attempted to restart an unauthorized process: {target}", targetProcess);
            return;
        }

        logger.LogInformation("Executing restart mitigation for: {target}", targetProcess);

        try
        {
            var processes = Process.GetProcessesByName(targetProcess);
            
            if (processes.Length == 0)
            {
                logger.LogInformation("Process {target} is not currently running.", targetProcess);
                return;
            }

            foreach (var proc in processes)
            {
                proc.Kill();
                logger.LogInformation("Successfully terminated {target} (PID: {id}). OS will restart the service.", proc.ProcessName, proc.Id);
            }
        }
        catch (Exception ex)
        {
            logger.LogError("Failed to terminate {target}. Ensure the agent has Administrator/root privileges. Error: {msg}", targetProcess, ex.Message);
        }
    }
}