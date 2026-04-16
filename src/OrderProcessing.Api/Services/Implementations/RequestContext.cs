using OrderProcessing.Api.Services.Contracts;

namespace OrderProcessing.Api.Services.Implementations;

public sealed class RequestContext : IRequestContext
{
    public RequestContext(IHttpContextAccessor httpContextAccessor)
    {
        CorrelationId = Guid.NewGuid();
        StartTimeUtc = DateTime.UtcNow;
        UserAgent = httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString() ?? "unknown";
    }

    public Guid CorrelationId { get; }
    public DateTime StartTimeUtc { get; }
    public string UserAgent { get; }
}
