using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MyBuddy.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<MyBuddyDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("MyBuddy")
                ?? throw new InvalidOperationException("ConnectionStrings:MyBuddy is not configured.");
            options.UseSqlServer(connectionString);
        });

        return services;
    }
}
