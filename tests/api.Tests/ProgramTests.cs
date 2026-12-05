using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace api.Tests;

public class ProgramTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ProgramTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Test_Health()
    {
        var response = await _client.GetAsync("/health");
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.Equal("healthy", content?.Status);
    }

    [Fact]
    public async Task Test_Calculate()
    {
        var response = await _client.GetAsync("/calculate?a=10&b=20");
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<CalculateResponse>();
        Assert.Equal(30, content?.Result);
    }
}

public record HealthResponse(string Status);
public record CalculateResponse(int Result);
