using MarketPulse.Core.Options;
using MarketPulse.MarketData;
using Microsoft.Extensions.Options;

namespace MarketPulse.UnitTests;

public sealed class MarketDataProviderTests
{
    [Fact]
    public async Task Unconfigured_provider_refuses_to_invent_quotes()
    {
        var provider = new UnconfiguredMarketDataProvider(Options.Create(new MarketPulseOptions()));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => provider.GetQuoteAsync(new QuoteRequest("AAPL"), CancellationToken.None));

        Assert.Contains("will not invent stock prices", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(provider.IsConfigured);
    }
}
