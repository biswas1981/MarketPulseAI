using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Models;

namespace MarketPulse.Infrastructure.Health;

public sealed class LlmHealthCheck : IModuleHealthCheck
{
    private readonly ILlmClient _llmClient;
    private readonly IClock _clock;

    public LlmHealthCheck(ILlmClient llmClient, IClock clock)
    {
        _llmClient = llmClient;
        _clock = clock;
    }

    public string ModuleName => "MarketPulse.Infrastructure.Llm";

    public Task<ModuleHealth> CheckAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var health = _llmClient.IsConfigured
            ? new ModuleHealth(
                ModuleName,
                HealthState.Degraded,
                $"LLM provider '{_llmClient.ProviderName}' has credentials, but the adapter is not implemented in this foundation prompt.",
                _clock.UtcNow,
                new Dictionary<string, string> { ["provider"] = _llmClient.ProviderName })
            : new ModuleHealth(
                ModuleName,
                HealthState.NotConfigured,
                "No LLM API key is configured. Research generation stays disabled until a provider is added.",
                _clock.UtcNow,
                new Dictionary<string, string> { ["provider"] = _llmClient.ProviderName });

        return Task.FromResult(health);
    }
}
