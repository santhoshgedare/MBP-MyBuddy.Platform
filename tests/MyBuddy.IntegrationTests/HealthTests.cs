using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MyBuddy.Infrastructure;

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

    [Fact]
    public async Task EmployeeEndpoints_RequireAuthentication()
    {
        await using var application = new WebApplicationFactory<Program>();
        using var client = application.CreateClient();

        using var response = await client.GetAsync("/api/employees");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task OrganizationEndpoints_RequireAuthentication()
    {
        await using var application = new WebApplicationFactory<Program>();
        using var client = application.CreateClient();

        using var response = await client.GetAsync("/api/organization/current");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public void DatabaseContext_UsesConfiguredSqlServerConnection()
    {
        const string connectionString = "Server=localhost;Database=MyBuddy;Integrated Security=true";
        using var application = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:MyBuddy"] = connectionString
                })));
        using var scope = application.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MyBuddyDbContext>();

        Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", db.Database.ProviderName);
        var actual = new SqlConnectionStringBuilder(db.Database.GetConnectionString());
        Assert.Equal("localhost", actual.DataSource);
        Assert.Equal("MyBuddy", actual.InitialCatalog);
        Assert.True(actual.IntegratedSecurity);
    }
}
