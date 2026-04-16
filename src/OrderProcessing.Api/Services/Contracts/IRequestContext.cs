namespace OrderProcessing.Api.Services.Contracts;

public interface IRequestContext
{
    Guid CorrelationId { get; }
    DateTime StartTimeUtc { get; }
    string UserAgent { get; }
}
