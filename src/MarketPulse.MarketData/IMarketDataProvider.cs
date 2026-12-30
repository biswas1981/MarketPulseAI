using MarketPulse.Core.Models;

namespace MarketPulse.MarketData;

public sealed record QuoteRequest(string Symbol);

public sealed record MarketQuote(
    string Symbol,
    decimal LastPrice,
    DataProvenance Provenance);

public interface IMarketDataProvider
{
    string ProviderName { get; }

    bool IsConfigured { get; }

    Task<MarketQuote> GetQuoteAsync(QuoteRequest request, CancellationToken cancellationToken);
}
