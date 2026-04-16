namespace OrderProcessing.Api.Services.Contracts;

public interface IRandomGenerator
{
    int NextProcessingDelayMilliseconds();
}
