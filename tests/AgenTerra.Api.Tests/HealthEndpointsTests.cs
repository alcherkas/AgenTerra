using System.Net;
using System.Net.Http.Json;
using AgenTerra.Api.Models;

namespace AgenTerra.Api.Tests;

public class HealthEndpointsTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public HealthEndpointsTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Health_ReturnsHealthy()
    {
        // Act
        var response = await _client.GetAsync("/api/health");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(result);
        Assert.Equal("healthy", result.Status);
        Assert.NotNull(result.Version);
    }

    [Fact]
    public async Task Info_ReturnsApiInfo()
    {
        // Act
        var response = await _client.GetAsync("/api/info");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<InfoResponse>();
        Assert.NotNull(result);
        Assert.Equal("AgenTerra", result.Name);
        Assert.NotNull(result.Version);
        Assert.NotNull(result.Features);
        Assert.True(result.Features.Reasoning);
        Assert.True(result.Features.DocumentReading);
        Assert.True(result.Features.SessionState);
    }

    [Fact]
    public async Task Root_RedirectsToSwagger()
    {
        // Act
        var response = await _client.GetAsync("/");

        // Assert - Should get a redirect (302) or OK if redirect is followed
        Assert.True(
            response.StatusCode == HttpStatusCode.OK || 
            response.StatusCode == HttpStatusCode.Redirect ||
            response.StatusCode == HttpStatusCode.Found,
            $"Expected redirect or OK, got {response.StatusCode}");
    }
}
