using System.Net.Http.Json;
using CastleEscape.Contracts.Patterns;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CastleEscape.Server.Tests;

public class PatternEndpointTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    public static TheoryData<string> DemoKeys => new(CastleEscape.Game.PatternDemos.PatternDemoCatalog.All.Select(d => d.Key));

    [Theory]
    [MemberData(nameof(DemoKeys))]
    public async Task EveryDemo_HasAWorkingEndpoint(string key)
    {
        var response = await factory.CreateClient().PostAsync($"/api/patterns/{key}/demo", null, Api.Ct);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<PatternDemoResponse>(Api.Json, Api.Ct);

        Assert.NotNull(result);
        Assert.NotEmpty(result.Trace);
    }

    [Fact]
    public async Task UnknownPattern_Is404()
    {
        var response = await factory.CreateClient().GetAsync("/api/patterns/no-such-pattern", Api.Ct);

        Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
    }
}
