using System.Net.Http.Json;
using MarketPulse.Core.Abstractions;
using MarketPulse.Core.Models;
using MarketPulse.Core.Options;
using Microsoft.Extensions.Options;

namespace MarketPulse.Infrastructure.Health;

public sealed class PredictionEngineHealthCheck : IModuleHealthCheck
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IClock _clock;
    private readonly MarketPulseOptions _options;

    public PredictionEngineHealthCheck(
        IHttpClientFactory httpClientFactory,
        IClock clock,
        IOptions<MarketPulseOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _clock = clock;
        _options = options.Value;
    }

    public string ModuleName => "MarketPulse.PredictionEngine";

    public async Task<ModuleHealth> CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("PredictionEngine");
            using var response = await client.GetAsync("/health", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new ModuleHealth(
                    ModuleName,
                    HealthState.Unhealthy,
                    $"Prediction engine returned HTTP {(int)response.StatusCode}.",
                    _clock.UtcNow,
                    new Dictionary<string, string> { ["baseUrl"] = _options.PredictionEngineBaseUrl });
            }

            var payload = await response.Content.ReadFromJsonAsync<PredictionEngineHealthPayload>(cancellationToken);
            return new ModuleHealth(
                ModuleName,
                HealthState.Healthy,
                payload?.Note ?? "Prediction engine responded.",
                _clock.UtcNow,
                new Dictionary<string, string>
                {
                    ["baseUrl"] = _options.PredictionEngineBaseUrl,
                    ["modelsLoaded"] = (payload?.ModelsLoaded ?? false).ToString()
                });
        }
        catch (Exception ex)
        {
            return new ModuleHealth(
                ModuleName,
                HealthState.Degraded,
                "Prediction engine is not reachable. Start it with scripts/start-dev.ps1.",
                _clock.UtcNow,
                new Dictionary<string, string>
                {
                    ["baseUrl"] = _options.PredictionEngineBaseUrl,
                    ["error"] = ex.Message
                });
        }
    }

    private sealed class PredictionEngineHealthPayload
    {
        public string? Status { get; set; }

        public bool ModelsLoaded { get; set; }

        public string? Note { get; set; }
    }
}
