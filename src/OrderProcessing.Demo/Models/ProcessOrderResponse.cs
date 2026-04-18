namespace OrderProcessing.Demo.Models;

internal sealed class ProcessOrderResponse
{
    public Guid CorrelationId { get; set; }
    public DateTime StartTimeUtc { get; set; }
    public DateTime CompletedAtUtc { get; set; }
    public string UserAgent { get; set; } = string.Empty;
    public string ProcessingResult { get; set; } = string.Empty;
    public string OrderReference { get; set; } = string.Empty;
    public int ProcessingDurationMilliseconds { get; set; }
}
