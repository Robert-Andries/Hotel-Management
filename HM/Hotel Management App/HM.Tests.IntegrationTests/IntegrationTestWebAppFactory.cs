using HM.Infrastructure.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HM.Tests.IntegrationTests;

public class IntegrationTestWebAppFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));
            services.RemoveAll(typeof(DbContextOptions));
            services.RemoveAll(typeof(ApplicationDbContext));

            // Remove the configuration that calls UseSqlServer
            var contextOptionsConfig = services.FirstOrDefault(d =>
                d.ServiceType.Name == "IDbContextOptionsConfiguration`1" &&
                d.ServiceType.GenericTypeArguments.Length == 1 &&
                d.ServiceType.GenericTypeArguments[0] == typeof(ApplicationDbContext));

            if (contextOptionsConfig != null) services.Remove(contextOptionsConfig);

            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseInMemoryDatabase(GetDatabaseName());
            });
        });
    }

    /// <summary>
    ///     Name of the InMemory database. Called each time a DbContext is configured, i.e. once per DI scope,
    ///     so by default every scope gets its own empty database.
    /// </summary>
    protected virtual string GetDatabaseName()
    {
        return Guid.NewGuid().ToString();
    }
}