using OrderProcessing.Api.Services.Contracts;

namespace OrderProcessing.Api.Services.Implementations;

public sealed class RandomGenerator : IRandomGenerator
{
    public int NextProcessingDelayMilliseconds()
    {
        return Random.Shared.Next(150, 901);
    }
}
