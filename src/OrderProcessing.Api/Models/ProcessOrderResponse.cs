namespace OrderProcessing.Api.Models;

public sealed class ProcessOrderResponse
{
    public Guid CorrelationId { get; init; }
    public DateTime StartTimeUtc { get; init; }
    public DateTime CompletedAtUtc { get; init; }
    public string UserAgent { get; init; } = string.Empty;
    public string ProcessingResult { get; init; } = string.Empty;
    public string OrderReference { get; init; } = string.Empty;
    public int ProcessingDurationMilliseconds { get; init; }
}
