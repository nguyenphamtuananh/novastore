using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NovaStore.Application.Interfaces;
using NovaStore.Application.Options;
using NovaStore.Domain.Entities;
using NovaStore.Infrastructure.Persistence;
using NovaStore.Infrastructure.Services;

namespace NovaStore.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));
        services.Configure<SiteSettingsOptions>(configuration.GetSection(SiteSettingsOptions.SectionName));
        services.Configure<VnPayOptions>(configuration.GetSection(VnPayOptions.SectionName));
        services.Configure<PayPalOptions>(configuration.GetSection(PayPalOptions.SectionName));
        services.Configure<StripeOptions>(configuration.GetSection(StripeOptions.SectionName));
        services.Configure<MailChimpOptions>(configuration.GetSection(MailChimpOptions.SectionName));
        services.Configure<SmtpOptions>(configuration.GetSection(SmtpOptions.SectionName));
        services.Configure<BrevoOptions>(configuration.GetSection(BrevoOptions.SectionName));
        services.Configure<LiveChatOptions>(configuration.GetSection(LiveChatOptions.SectionName));

        var provider = configuration[$"{DatabaseOptions.SectionName}:Provider"]?.Trim() ?? "SqlServer";
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is missing. Configure it via appsettings or environment variables.");

        services.AddDbContext<NovaStoreDbContext>(options =>
        {
            if (string.Equals(provider, "Sqlite", StringComparison.OrdinalIgnoreCase))
            {
                EnsureSqliteDirectoryExists(connectionString);
                options.UseSqlite(connectionString);
            }
            else
            {
                options.UseSqlServer(connectionString, sql =>
                    sql.MigrationsAssembly(typeof(NovaStoreDbContext).Assembly.FullName));
            }
        });

        services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IAdminDashboardService, AdminDashboardService>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<IVnPayService, VnPayService>();

        // Typed HttpClient via IHttpClientFactory (NO manual new HttpClient())
        services.AddHttpClient<IPayPalService, PayPalService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });
        services.AddHttpClient<IStripeService, StripeService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });
        services.AddHttpClient<IEmailMarketingService, EmailMarketingService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        return services;
    }

    private static void EnsureSqliteDirectoryExists(string connectionString)
    {
        var dataSource = connectionString
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault(part =>
                part.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase) ||
                part.StartsWith("DataSource=", StringComparison.OrdinalIgnoreCase) ||
                part.StartsWith("Filename=", StringComparison.OrdinalIgnoreCase));

        if (dataSource is null) return;

        var eqIndex = dataSource.IndexOf('=');
        if (eqIndex < 0) return;

        var dbPath = dataSource[(eqIndex + 1)..].Trim();
        if (string.IsNullOrWhiteSpace(dbPath) || string.Equals(dbPath, ":memory:", StringComparison.OrdinalIgnoreCase))
            return;

        var dir = Path.GetDirectoryName(Path.GetFullPath(dbPath));
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }
    }
}
