using System.Diagnostics;
using System.Text.Json;

namespace AutoHealingAgent.Collectors;

public class MetricsCollector
{
    private static List<byte[]> _memoryLeakSimulation = new List<byte[]>();

    public static string Collect()
    {
        // Виділяємо ~15 MB
        var leakedMemory = new byte[15 * 1024 * 1024];
        
        // ПРИМУСОВО записуємо дані, щоб ОС перенесла це у фізичну RAM (Working Set)
        Array.Fill(leakedMemory, (byte)1); 
        
        _memoryLeakSimulation.Add(leakedMemory);

        var currentProcess = Process.GetCurrentProcess();
        currentProcess.Refresh(); 
        
        var memoryUsedMb = currentProcess.WorkingSet64 / (1024 * 1024);

        var metricsData = new
        {
            event_type = "system_metrics",
            process_name = currentProcess.ProcessName,
            memory_usage_mb = memoryUsedMb,
            timestamp = DateTimeOffset.UtcNow
        };

        return JsonSerializer.Serialize(metricsData);
    }
}