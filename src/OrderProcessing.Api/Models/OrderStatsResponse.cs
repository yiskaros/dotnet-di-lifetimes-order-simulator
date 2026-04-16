namespace OrderProcessing.Api.Models;

public sealed class OrderStatsResponse
{
    public long TotalOrdersProcessed { get; init; }
    public double AverageProcessingTimeMilliseconds { get; init; }
    public IReadOnlyCollection<int> LastFiveProcessingDurationsMilliseconds { get; init; } = [];
}
