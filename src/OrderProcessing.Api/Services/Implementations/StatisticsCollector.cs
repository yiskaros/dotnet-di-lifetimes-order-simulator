using OrderProcessing.Api.Models;
using OrderProcessing.Api.Services.Contracts;

namespace OrderProcessing.Api.Services.Implementations;

public sealed class StatisticsCollector : IStatisticsCollector
{
    private readonly object _sync = new();
    private readonly Queue<int> _lastFiveDurations = new();
    private long _totalOrdersProcessed;
    private long _totalDurationMilliseconds;

    public void RecordProcessingDuration(TimeSpan duration)
    {
        var normalized = Math.Max(0, (int)Math.Round(duration.TotalMilliseconds));

        lock (_sync)
        {
            _totalOrdersProcessed++;
            _totalDurationMilliseconds += normalized;

            _lastFiveDurations.Enqueue(normalized);
            if (_lastFiveDurations.Count > 5)
            {
                _lastFiveDurations.Dequeue();
            }
        }
    }

    public OrderStatsResponse GetCurrentStats()
    {
        lock (_sync)
        {
            var average = _totalOrdersProcessed == 0
                ? 0
                : (double)_totalDurationMilliseconds / _totalOrdersProcessed;

            return new OrderStatsResponse
            {
                TotalOrdersProcessed = _totalOrdersProcessed,
                AverageProcessingTimeMilliseconds = Math.Round(average, 2),
                LastFiveProcessingDurationsMilliseconds = _lastFiveDurations.ToArray()
            };
        }
    }
}
