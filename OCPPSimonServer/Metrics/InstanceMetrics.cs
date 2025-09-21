namespace OCPPSimonServer.Metrics
{
    public class InstanceMetrics
    {
        public string InstanceId { get; set; } = default!;
        public int ActiveConnections { get; set; }

        // Future use
        // public double CpuUsagePercent { get; set; }
        // public double MemoryUsageMb { get; set; }
        // public int MessagesPerMinute { get; set; }
        // public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
