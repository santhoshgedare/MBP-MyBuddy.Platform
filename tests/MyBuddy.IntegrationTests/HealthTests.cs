using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MyBuddy.IntegrationTests;

public class HealthTests
{
    [Fact]
    public async Task Health_ReturnsHealthyWithoutDatabaseConfiguration()
    {
        await using var application = new WebApplicationFactory<Program>();
        using var client = application.CreateClient();

        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
