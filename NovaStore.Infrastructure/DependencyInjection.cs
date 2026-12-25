using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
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
        services.Configure<SupabaseStorageOptions>(configuration.GetSection(SupabaseStorageOptions.SectionName));
        services.Configure<LiveChatOptions>(configuration.GetSection(LiveChatOptions.SectionName));

        var provider = configuration[$"{DatabaseOptions.SectionName}:Provider"]?.Trim() ?? "SqlServer";
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is missing. Configure it via appsettings or environment variables.");

        services.AddDbContext<NovaStoreDbContext>(options =>
        {
            if (IsPostgreSqlProvider(provider, connectionString))
            {
                options.UseNpgsql(BuildNpgsqlConnectionString(connectionString));
            }
            else if (string.Equals(provider, "Sqlite", StringComparison.OrdinalIgnoreCase))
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
        services.AddScoped<ICouponService, CouponService>();
        services.AddScoped<IChatService, ChatService>();
        services.AddScoped<IAdminDashboardService, AdminDashboardService>();
        services.AddScoped<LocalFileStorageService>();
        services.AddScoped<IFileStorageService, SupabaseStorageFileStorageService>();
        services.AddScoped<IVnPayService, VnPayService>();

        // Typed HttpClient via IHttpClientFactory (NO manual new HttpClient())
        services.AddHttpClient("SupabaseStorage", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });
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

    private static bool IsPostgreSqlProvider(string provider, string connectionString)
    {
        return provider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase)
               || provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase)
               || provider.Equals("Npgsql", StringComparison.OrdinalIgnoreCase)
               || provider.Equals("Supabase", StringComparison.OrdinalIgnoreCase)
               || connectionString.TrimStart().StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
               || connectionString.TrimStart().StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildNpgsqlConnectionString(string rawConnectionString)
    {
        var trimmed = rawConnectionString.Trim();
        NpgsqlConnectionStringBuilder builder;

        if (trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(trimmed);
            var userInfo = uri.UserInfo;
            var colonIdx = userInfo.IndexOf(':');
            var username = colonIdx >= 0 ? Uri.UnescapeDataString(userInfo[..colonIdx]) : Uri.UnescapeDataString(userInfo);
            var password = colonIdx >= 0 ? Uri.UnescapeDataString(userInfo[(colonIdx + 1)..]) : string.Empty;
            var dbPath = uri.AbsolutePath.Trim('/');

            builder = new NpgsqlConnectionStringBuilder
            {
                Host = uri.Host,
                Port = uri.Port > 0 ? uri.Port : 5432,
                Database = string.IsNullOrWhiteSpace(dbPath) ? "postgres" : Uri.UnescapeDataString(dbPath),
                Username = username,
                Password = password,
                SslMode = SslMode.Require
            };

            if (!string.IsNullOrWhiteSpace(uri.Query))
            {
                var pairs = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
                foreach (var pair in pairs)
                {
                    var eqIdx = pair.IndexOf('=');
                    if (eqIdx <= 0) continue;
                    var key = Uri.UnescapeDataString(pair[..eqIdx]).Trim();
                    var val = Uri.UnescapeDataString(pair[(eqIdx + 1)..]).Trim();
                    if (key.Equals("sslmode", StringComparison.OrdinalIgnoreCase) &&
                        TryParseSslMode(val, out var sslMode))
                    {
                        builder.SslMode = sslMode;
                    }
                }
            }
        }
        else
        {
            builder = new NpgsqlConnectionStringBuilder(trimmed);
            if ((builder.Host?.Contains("supabase", StringComparison.OrdinalIgnoreCase) ?? false) &&
                builder.SslMode == SslMode.Prefer)
            {
                builder.SslMode = SslMode.Require;
            }
        }

        builder.Pooling = true;
        builder.KeepAlive = 30;
        builder.Timeout = 30;
        builder.CommandTimeout = 30;

        if (builder.Port == 6543)
        {
            builder.NoResetOnClose = true;
            builder.MaxAutoPrepare = 0;
        }

        return builder.ConnectionString;
    }

    private static bool TryParseSslMode(string value, out SslMode sslMode)
    {
        switch (value.ToLowerInvariant())
        {
            case "disable":
                sslMode = SslMode.Disable;
                return true;
            case "allow":
                sslMode = SslMode.Allow;
                return true;
            case "prefer":
                sslMode = SslMode.Prefer;
                return true;
            case "require":
                sslMode = SslMode.Require;
                return true;
            case "verify-ca":
            case "verifyca":
                sslMode = SslMode.VerifyCA;
                return true;
            case "verify-full":
            case "verifyfull":
                sslMode = SslMode.VerifyFull;
                return true;
            default:
                sslMode = SslMode.Require;
                return false;
        }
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
