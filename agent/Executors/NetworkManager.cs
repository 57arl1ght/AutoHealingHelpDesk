using System.Diagnostics;
using System.Runtime.Versioning;
using Microsoft.Extensions.Logging;

namespace AutoHealingAgent.Executors;

[SupportedOSPlatform("windows")]
public class NetworkManager
{
    // Blocks a malicious IP address using Windows Firewall (requires Administrator privileges)
    public static void BlockIpAddress(string ipAddress, ILogger logger)
    {
        // Basic validation to prevent command injection
        if (string.IsNullOrWhiteSpace(ipAddress) || ipAddress.Length > 45)
        {
            logger.LogWarning("Invalid IP address format received for blocking: {ip}", ipAddress);
            return;
        }

        logger.LogWarning("SECURITY ACTION: Attempting to block malicious IP: {ip} via Windows Firewall...", ipAddress);

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "netsh",
                Arguments = $"advfirewall firewall add rule name=\"AutoHealing_Block_{ipAddress}\" dir=in action=block remoteip={ipAddress}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process != null)
            {
                process.WaitForExit();
                if (process.ExitCode == 0)
                {
                    logger.LogInformation("Successfully blocked IP address {ip} in Windows Firewall.", ipAddress);
                }
                else
                {
                    logger.LogError("Failed to block IP. Firewall command exited with code {code}. Make sure agent runs as Administrator.", process.ExitCode);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogError("Exception occurred while trying to block IP {ip}. Error: {msg}", ipAddress, ex.Message);
        }
    }
}