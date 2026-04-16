using Microsoft.AspNetCore.Mvc;
using OrderProcessing.Api.Models;
using OrderProcessing.Api.Services.Contracts;

namespace OrderProcessing.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class OrdersController : ControllerBase
{
    private readonly IOrderProcessor _orderProcessor;
    private readonly IStatisticsCollector _statisticsCollector;

    public OrdersController(IOrderProcessor orderProcessor, IStatisticsCollector statisticsCollector)
    {
        _orderProcessor = orderProcessor;
        _statisticsCollector = statisticsCollector;
    }

    [HttpPost("process")]
    public async Task<ActionResult<ProcessOrderResponse>> ProcessOrder(
        [FromBody] ProcessOrderRequest request,
        CancellationToken cancellationToken)
    {
        request.OrderReference = request.OrderReference?.Trim();

        if (string.IsNullOrWhiteSpace(request.OrderReference))
        {
            ModelState.AddModelError(nameof(request.OrderReference), "OrderReference is required.");
            return ValidationProblem(ModelState);
        }

        var response = await _orderProcessor.ProcessAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpGet("stats")]
    public ActionResult<OrderStatsResponse> GetStats()
    {
        var stats = _statisticsCollector.GetCurrentStats();
        return Ok(stats);
    }
}
