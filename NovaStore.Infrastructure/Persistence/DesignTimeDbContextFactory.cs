using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace NovaStore.Infrastructure.Persistence;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<NovaStoreDbContext>
{
    public NovaStoreDbContext CreateDbContext(string[] args)
    {
        var envConnection = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        var connectionString = envConnection;

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            var basePath = Directory.GetCurrentDirectory();
            var webSettingsPath = Path.Combine(basePath, "NovaStore.Web");
            if (!Directory.Exists(webSettingsPath))
            {
                webSettingsPath = Path.GetFullPath(Path.Combine(basePath, "..", "NovaStore.Web"));
            }

            if (Directory.Exists(webSettingsPath))
            {
                var config = new ConfigurationBuilder()
                    .SetBasePath(webSettingsPath)
                    .AddJsonFile("appsettings.json", optional: true)
                    .AddJsonFile("appsettings.Development.json", optional: true)
                    .AddEnvironmentVariables()
                    .Build();

                connectionString = config.GetConnectionString("DefaultConnection");
            }
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = "Server=localhost,1433;Database=NovaStoreDb;Trusted_Connection=False;TrustServerCertificate=True;";
        }

        var optionsBuilder = new DbContextOptionsBuilder<NovaStoreDbContext>();
        optionsBuilder.UseSqlServer(connectionString, sql =>
            sql.MigrationsAssembly(typeof(NovaStoreDbContext).Assembly.FullName));

        return new NovaStoreDbContext(optionsBuilder.Options);
    }
}
