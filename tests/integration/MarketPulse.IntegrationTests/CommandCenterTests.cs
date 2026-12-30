using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MarketPulse.IntegrationTests;

public sealed class CommandCenterTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public CommandCenterTests(ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Submit_approve_executes_workflow_and_persists_artifacts()
    {
        var submit = await _client.PostAsJsonAsync("/api/commands", new
        {
            text = "Generate today's Indian market report and create a YouTube video."
        });
        Assert.Equal(HttpStatusCode.Created, submit.StatusCode);

        var created = await submit.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetGuid();
        Assert.Equal("AwaitingApproval", created.GetProperty("status").GetString());
        Assert.True(created.GetProperty("planPreview").GetArrayLength() >= 5);

        var approve = await _client.PostAsJsonAsync($"/api/commands/{id}/approve", new { approvedBy = "integration-test" });
        approve.EnsureSuccessStatusCode();

        var detail = await approve.Content.ReadFromJsonAsync<JsonElement>();
        var status = detail.GetProperty("status").GetString();
        Assert.True(status is "Completed" or "CompletedWithWarnings", $"Unexpected status {status}");
        Assert.Equal(100, detail.GetProperty("progressPercent").GetInt32());
        Assert.True(detail.GetProperty("artifacts").GetArrayLength() >= 2);

        var history = await _client.GetFromJsonAsync<JsonElement>("/api/commands/history?take=5");
        Assert.Equal(JsonValueKind.Array, history.ValueKind);
        Assert.True(history.GetArrayLength() >= 1);
    }
}