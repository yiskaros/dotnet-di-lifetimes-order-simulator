using OrderProcessing.Api.Models;

namespace OrderProcessing.Api.Services.Contracts;

public interface IOrderProcessor
{
    Task<ProcessOrderResponse> ProcessAsync(ProcessOrderRequest request, CancellationToken cancellationToken);
}
