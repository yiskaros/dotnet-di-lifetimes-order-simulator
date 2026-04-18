namespace OrderProcessing.Demo.Models;

internal sealed class OrderStatsResponse
{
    public long TotalOrdersProcessed { get; set; }
    public double AverageProcessingTimeMilliseconds { get; set; }
    public List<int> LastFiveProcessingDurationsMilliseconds { get; set; } = [];
}
