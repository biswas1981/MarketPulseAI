using MarketPulse.Core.Options;
using Microsoft.Extensions.Options;

namespace MarketPulse.MarketData;

public sealed class UnconfiguredMarketDataProvider : IMarketDataProvider
{
    private readonly MarketDataOptions _options;

    public UnconfiguredMarketDataProvider(IOptions<MarketPulse.Core.Options.MarketPulseOptions> options)
    {
        _options = options.Value.MarketData;
    }

    public string ProviderName => string.IsNullOrWhiteSpace(_options.Provider) ? "None" : _options.Provider;

    public bool IsConfigured =>
        !string.Equals(ProviderName, "None", StringComparison.OrdinalIgnoreCase)
        && !string.IsNullOrWhiteSpace(_options.ApiKey);

    public Task<MarketQuote> GetQuoteAsync(QuoteRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        throw new InvalidOperationException(
            "No authorized market data provider is configured. MarketPulse AI will not invent stock prices, news, or market statistics.");
    }
}
