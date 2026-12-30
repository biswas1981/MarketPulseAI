using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MarketPulse.IntegrationTests;

public sealed class SystemApiTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public SystemApiTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Health_endpoint_returns_ok()
    {
        var response = await _client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Status_endpoint_returns_real_module_health_without_invented_prices()
    {
        var response = await _client.GetAsync("/api/system/status");
        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        Assert.Equal("MarketPulse AI", root.GetProperty("applicationName").GetString());
        Assert.True(root.GetProperty("modules").GetArrayLength() >= 8);
        Assert.False(root.GetProperty("safety").GetProperty("allowAutomatedTrading").GetBoolean());

        var payload = root.GetRawText();
        Assert.DoesNotContain("\"lastPrice\"", payload, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Refresh_writes_audit_and_returns_status()
    {
        var refresh = await _client.PostAsync("/api/system/refresh", content: null);
        refresh.EnsureSuccessStatusCode();

        var audit = await _client.GetFromJsonAsync<JsonElement>("/api/audit?take=20");
        Assert.Equal(JsonValueKind.Array, audit.ValueKind);
        Assert.True(audit.GetArrayLength() > 0);
    }

    [Fact]
    public async Task Publish_guard_rejects_unapproved_uploads()
    {
        var response = await _client.PostAsJsonAsync("/api/safety/publish-guard", new
        {
            approvalState = 1,
            explicitUserApproval = false
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }
}
