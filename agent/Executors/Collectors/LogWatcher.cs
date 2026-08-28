using System.Diagnostics;
using System.Text.Json;
using System.Runtime.Versioning;

namespace AutoHealingAgent.Collectors;

[SupportedOSPlatform("windows")]
public class LogWatcher
{
    // Keeping track of the last read log index to avoid processing the same events twice.
    private static int _lastLogEntriesCount = 0;

    public static string? CollectNewSecurityEvents()
    {
        try
        {
            // For the prototype, we monitor the "Application" log. 
            // In a strict security environment, this would target the "Security" log 
            // to hunt for Event ID 4625 (Failed Logon).
            using EventLog appLog = new EventLog("Application");
            
            int currentCount = appLog.Entries.Count;
            
            // Initialization: just set the baseline on the first run
            if (_lastLogEntriesCount == 0) 
            {
                _lastLogEntriesCount = currentCount;
                return null;
            }

            int newEntriesCount = currentCount - _lastLogEntriesCount;
            if (newEntriesCount > 0)
            {
                // Scan only the newly added entries
                for (int i = _lastLogEntriesCount; i < currentCount; i++)
                {
                    EventLogEntry entry = appLog.Entries[i];
                    
                    // Looking for Errors or specific access violation keywords
                    if (entry.EntryType == EventLogEntryType.Error)
                    {
                        var securityData = new
                        {
                            event_type = "security_log",
                            source = entry.Source,
                            // Truncating the message so we don't send massive payloads to the Python core
                            message = entry.Message.Substring(0, Math.Min(entry.Message.Length, 150)), 
                            timestamp = DateTimeOffset.UtcNow
                        };
                        
                        _lastLogEntriesCount = currentCount;
                        return JsonSerializer.Serialize(securityData);
                    }
                }
                
                // Update the tracker even if no errors were found
                _lastLogEntriesCount = currentCount; 
            }
        }
        catch (Exception)
        {
            // Silently ignore access permission issues for now.
            // Reading the "Security" log usually requires running the agent as Administrator.
        }
        
        return null;
    }
}