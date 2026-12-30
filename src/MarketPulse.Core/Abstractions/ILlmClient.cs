namespace MarketPulse.Core.Abstractions;

public sealed record LlmRequest(
    string SystemPrompt,
    string UserPrompt,
    string Purpose,
    double Temperature = 0.2);

public sealed record LlmResponse(
    string Provider,
    string Model,
    string Content,
    DateTimeOffset CompletedAtUtc,
    bool IsConfigured);

public interface ILlmClient
{
    string ProviderName { get; }

    bool IsConfigured { get; }

    Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken);
}
