using System.Diagnostics;
using OrderProcessing.Api.Models;
using OrderProcessing.Api.Services.Contracts;

namespace OrderProcessing.Api.Services.Implementations;

public sealed class OrderProcessor : IOrderProcessor
{
    private readonly IRequestContext _requestContext;
    private readonly IStatisticsCollector _statisticsCollector;

    public OrderProcessor(IRequestContext requestContext, IStatisticsCollector statisticsCollector)
    {
        _requestContext = requestContext;
        _statisticsCollector = statisticsCollector;
    }

    public async Task<ProcessOrderResponse> ProcessAsync(ProcessOrderRequest request, CancellationToken cancellationToken)
    {
        var delayMs = Random.Shared.Next(150, 901);
        var stopwatch = Stopwatch.StartNew();

        await Task.Delay(delayMs, cancellationToken);

        stopwatch.Stop();
        var elapsed = stopwatch.Elapsed;
        var elapsedMs = (int)Math.Round(elapsed.TotalMilliseconds);
        _statisticsCollector.RecordProcessingDuration(elapsed);

        return new ProcessOrderResponse
        {
            CorrelationId = _requestContext.CorrelationId,
            StartTimeUtc = _requestContext.StartTimeUtc,
            CompletedAtUtc = DateTime.UtcNow,
            UserAgent = _requestContext.UserAgent,
            ProcessingResult = "Order processed successfully.",
            OrderReference = request.OrderReference ?? "N/A",
            ProcessingDurationMilliseconds = elapsedMs
        };
    }
}
