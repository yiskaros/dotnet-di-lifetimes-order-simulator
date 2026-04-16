using OrderProcessing.Api.Models;

namespace OrderProcessing.Api.Services.Contracts;

public interface IStatisticsCollector
{
    void RecordProcessingDuration(TimeSpan duration);
    OrderStatsResponse GetCurrentStats();
}
