using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Options;
using Microsoft.Extensions.Options;

namespace MarketPulse.Infrastructure.Llm;

public sealed class UnconfiguredLlmClient : ILlmClient
{
    private readonly IClock _clock;
    private readonly LlmOptions _options;

    public UnconfiguredLlmClient(IClock clock, IOptions<MarketPulseOptions> options)
    {
        _clock = clock;
        _options = options.Value.Llm;
    }

    public string ProviderName => string.IsNullOrWhiteSpace(_options.Provider) ? "None" : _options.Provider;

    public bool IsConfigured =>
        !string.Equals(ProviderName, "None", StringComparison.OrdinalIgnoreCase)
        && !string.IsNullOrWhiteSpace(_options.ApiKey);

    public Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsConfigured)
        {
            throw new InvalidOperationException(
                "No LLM provider is configured. Set MarketPulse:Llm:Provider and MarketPulse:Llm:ApiKey through user secrets or environment variables.");
        }

        throw new InvalidOperationException(
            $"LLM provider '{ProviderName}' is selected but the concrete adapter is not registered yet. Prompt 1 only installs the provider-independent contract.");
    }
}
