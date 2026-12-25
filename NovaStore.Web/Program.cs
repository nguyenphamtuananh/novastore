using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using NovaStore.Application.Options;
using NovaStore.Domain.Entities;
using NovaStore.Infrastructure;
using NovaStore.Infrastructure.Persistence;
using NovaStore.Web.Middleware;
using NovaStore.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Support dynamic PORT binding for Render / Railway / container hosts
var portEnv = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(portEnv) && int.TryParse(portEnv, out var port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

// Structured logging
builder.Logging.ClearProviders();
if (builder.Environment.IsProduction())
{
    builder.Logging.AddJsonConsole(options =>
    {
        options.IncludeScopes = true;
        options.TimestampFormat = "yyyy-MM-ddTHH:mm:ssZ ";
    });
}
else
{
    builder.Logging.AddSimpleConsole(options =>
    {
        options.SingleLine = true;
        options.TimestampFormat = "HH:mm:ss ";
    });
}

// Infrastructure (EF Core, Options, IHttpClientFactory, Services)
builder.Services.AddInfrastructure(builder.Configuration);

// Web services
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ISessionCartService, SessionCartService>();

// MVC
builder.Services.AddControllersWithViews();

// Allow Vietnamese UTF-8 characters to render directly in HTML / meta tags while preserving strict XSS escaping
builder.Services.AddSingleton(HtmlEncoder.Create(
    UnicodeRanges.BasicLatin,
    UnicodeRanges.Latin1Supplement,
    UnicodeRanges.LatinExtendedA,
    UnicodeRanges.LatinExtendedB,
    UnicodeRanges.LatinExtendedAdditional,
    UnicodeRanges.GeneralPunctuation,
    UnicodeRanges.CurrencySymbols));

// Session (for shopping cart & temporary checkout context)
var cookieSecurePolicy = builder.Environment.IsDevelopment()
    ? CookieSecurePolicy.SameAsRequest
    : CookieSecurePolicy.Always;

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".NovaStore.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = cookieSecurePolicy;
    options.IdleTimeout = TimeSpan.FromHours(2);
});

// Cookie Authentication (strict security settings)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = ".NovaStore.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = cookieSecurePolicy;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.LoginPath = "/dang-nhap";
        options.LogoutPath = "/dang-xuat";
        options.AccessDeniedPath = "/khong-co-quyen";
    });

builder.Services.AddAuthorization();

// Built-in Rate Limiting for auth and newsletter endpoints
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    options.AddPolicy("newsletter", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 6,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    options.AddPolicy("chat", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? httpContext.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

// Forwarded headers (Reverse Proxy / HTTPS termination on Render, Railway, Azure, IIS)
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Health checks (/health)
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");

var app = builder.Build();

// Auto-migrate & Seed (controlled by Database:AutoMigrateAndSeed)
using (var scope = app.Services.CreateScope())
{
    var dbOptions = scope.ServiceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    if (dbOptions.AutoMigrateAndSeed)
    {
        try
        {
            var db = scope.ServiceProvider.GetRequiredService<NovaStoreDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AppUser>>();
            if (db.Database.IsSqlite())
            {
                await db.Database.EnsureCreatedAsync();

                var existingCols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                await db.Database.OpenConnectionAsync();
                try
                {
                    await using var pragmaCmd = db.Database.GetDbConnection().CreateCommand();
                    pragmaCmd.CommandText = "PRAGMA table_info(\"Orders\");";
                    await using var reader = await pragmaCmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        existingCols.Add(reader.GetString(1));
                    }
                }
                finally
                {
                    await db.Database.CloseConnectionAsync();
                }

                if (!existingCols.Contains("SubtotalAmount"))
                    await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"Orders\" ADD COLUMN \"SubtotalAmount\" TEXT NOT NULL DEFAULT '0';");
                if (!existingCols.Contains("DiscountAmount"))
                    await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"Orders\" ADD COLUMN \"DiscountAmount\" TEXT NOT NULL DEFAULT '0';");
                if (!existingCols.Contains("CouponCode"))
                    await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"Orders\" ADD COLUMN \"CouponCode\" TEXT NULL;");
                await db.Database.ExecuteSqlRawAsync("UPDATE \"Orders\" SET \"SubtotalAmount\" = \"TotalAmount\" WHERE \"SubtotalAmount\" = '0' OR \"SubtotalAmount\" = 0;");

                await db.Database.ExecuteSqlRawAsync("""
                    CREATE TABLE IF NOT EXISTS "Coupons" (
                        "Id" INTEGER NOT NULL CONSTRAINT "PK_Coupons" PRIMARY KEY AUTOINCREMENT,
                        "Code" TEXT NOT NULL,
                        "Description" TEXT NULL,
                        "IsPercentage" INTEGER NOT NULL,
                        "DiscountValue" TEXT NOT NULL,
                        "MaxDiscountAmount" TEXT NULL,
                        "MinOrderAmount" TEXT NOT NULL,
                        "UsageLimit" INTEGER NULL,
                        "UsedCount" INTEGER NOT NULL DEFAULT 0,
                        "ExpiresAt" TEXT NULL,
                        "IsActive" INTEGER NOT NULL DEFAULT 1,
                        "CreatedAt" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );
                    CREATE UNIQUE INDEX IF NOT EXISTS "IX_Coupons_Code" ON "Coupons" ("Code");
                    CREATE TABLE IF NOT EXISTS "ChatMessages" (
                        "Id" INTEGER NOT NULL CONSTRAINT "PK_ChatMessages" PRIMARY KEY AUTOINCREMENT,
                        "UserId" INTEGER NOT NULL,
                        "IsFromBot" INTEGER NOT NULL DEFAULT 0,
                        "Content" TEXT NOT NULL,
                        "CreatedAt" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        CONSTRAINT "FK_ChatMessages_AppUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AppUsers" ("Id") ON DELETE CASCADE
                    );
                    CREATE INDEX IF NOT EXISTS "IX_ChatMessages_UserId_CreatedAt" ON "ChatMessages" ("UserId", "CreatedAt");
                    """);
            }
            else if (db.Database.IsNpgsql())
            {
                bool appTablesExist;
                await db.Database.OpenConnectionAsync();
                try
                {
                    await using var cmd = db.Database.GetDbConnection().CreateCommand();
                    cmd.CommandText = "SELECT EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'AppUsers');";
                    appTablesExist = await cmd.ExecuteScalarAsync() is true;
                }
                finally
                {
                    await db.Database.CloseConnectionAsync();
                }

                if (!appTablesExist)
                {
                    var creator = db.GetService<IRelationalDatabaseCreator>();
                    await creator.CreateTablesAsync();
                    logger.LogInformation("Created PostgreSQL tables in public schema.");
                }

                await db.Database.ExecuteSqlRawAsync("""
                    ALTER TABLE "Orders" ADD COLUMN IF NOT EXISTS "SubtotalAmount" numeric(18,2) NOT NULL DEFAULT 0;
                    ALTER TABLE "Orders" ADD COLUMN IF NOT EXISTS "DiscountAmount" numeric(18,2) NOT NULL DEFAULT 0;
                    ALTER TABLE "Orders" ADD COLUMN IF NOT EXISTS "CouponCode" character varying(40);
                    UPDATE "Orders" SET "SubtotalAmount" = "TotalAmount" WHERE "SubtotalAmount" = 0 AND "TotalAmount" > 0;
                    CREATE TABLE IF NOT EXISTS "Coupons" (
                        "Id" integer GENERATED BY DEFAULT AS IDENTITY,
                        "Code" character varying(40) NOT NULL,
                        "Description" character varying(200),
                        "IsPercentage" boolean NOT NULL,
                        "DiscountValue" numeric(18,2) NOT NULL,
                        "MaxDiscountAmount" numeric(18,2),
                        "MinOrderAmount" numeric(18,2) NOT NULL,
                        "UsageLimit" integer,
                        "UsedCount" integer NOT NULL DEFAULT 0,
                        "ExpiresAt" timestamp with time zone,
                        "IsActive" boolean NOT NULL DEFAULT TRUE,
                        "CreatedAt" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        CONSTRAINT "PK_Coupons" PRIMARY KEY ("Id")
                    );
                    CREATE UNIQUE INDEX IF NOT EXISTS "IX_Coupons_Code" ON "Coupons" ("Code");
                    CREATE TABLE IF NOT EXISTS "ChatMessages" (
                        "Id" integer GENERATED BY DEFAULT AS IDENTITY,
                        "UserId" integer NOT NULL,
                        "IsFromBot" boolean NOT NULL DEFAULT FALSE,
                        "Content" character varying(2000) NOT NULL,
                        "CreatedAt" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        CONSTRAINT "PK_ChatMessages" PRIMARY KEY ("Id"),
                        CONSTRAINT "FK_ChatMessages_AppUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AppUsers" ("Id") ON DELETE CASCADE
                    );
                    CREATE INDEX IF NOT EXISTS "IX_ChatMessages_UserId_CreatedAt" ON "ChatMessages" ("UserId", "CreatedAt");
                    """);
            }
            else
            {
                await db.Database.MigrateAsync();
                await db.Database.ExecuteSqlRawAsync("""
                    IF COL_LENGTH('Orders', 'SubtotalAmount') IS NULL
                        ALTER TABLE [Orders] ADD [SubtotalAmount] decimal(18,2) NOT NULL CONSTRAINT [DF_Orders_SubtotalAmount] DEFAULT 0;
                    IF COL_LENGTH('Orders', 'DiscountAmount') IS NULL
                        ALTER TABLE [Orders] ADD [DiscountAmount] decimal(18,2) NOT NULL CONSTRAINT [DF_Orders_DiscountAmount] DEFAULT 0;
                    IF COL_LENGTH('Orders', 'CouponCode') IS NULL
                        ALTER TABLE [Orders] ADD [CouponCode] nvarchar(40) NULL;
                    UPDATE [Orders] SET [SubtotalAmount] = [TotalAmount] WHERE [SubtotalAmount] = 0 AND [TotalAmount] > 0;
                    IF OBJECT_ID('Coupons', 'U') IS NULL
                    BEGIN
                        CREATE TABLE [Coupons] (
                            [Id] int NOT NULL IDENTITY(1,1),
                            [Code] nvarchar(40) NOT NULL,
                            [Description] nvarchar(200) NULL,
                            [IsPercentage] bit NOT NULL,
                            [DiscountValue] decimal(18,2) NOT NULL,
                            [MaxDiscountAmount] decimal(18,2) NULL,
                            [MinOrderAmount] decimal(18,2) NOT NULL,
                            [UsageLimit] int NULL,
                            [UsedCount] int NOT NULL CONSTRAINT [DF_Coupons_UsedCount] DEFAULT 0,
                            [ExpiresAt] datetime2 NULL,
                            [IsActive] bit NOT NULL CONSTRAINT [DF_Coupons_IsActive] DEFAULT 1,
                            [CreatedAt] datetime2 NOT NULL CONSTRAINT [DF_Coupons_CreatedAt] DEFAULT GETUTCDATE(),
                            CONSTRAINT [PK_Coupons] PRIMARY KEY ([Id])
                        );
                        CREATE UNIQUE INDEX [IX_Coupons_Code] ON [Coupons] ([Code]);
                    END
                    IF OBJECT_ID('ChatMessages', 'U') IS NULL
                    BEGIN
                        CREATE TABLE [ChatMessages] (
                            [Id] int NOT NULL IDENTITY(1,1),
                            [UserId] int NOT NULL,
                            [IsFromBot] bit NOT NULL CONSTRAINT [DF_ChatMessages_IsFromBot] DEFAULT 0,
                            [Content] nvarchar(2000) NOT NULL,
                            [CreatedAt] datetime2 NOT NULL CONSTRAINT [DF_ChatMessages_CreatedAt] DEFAULT GETUTCDATE(),
                            CONSTRAINT [PK_ChatMessages] PRIMARY KEY ([Id]),
                            CONSTRAINT [FK_ChatMessages_AppUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AppUsers] ([Id]) ON DELETE CASCADE
                        );
                        CREATE INDEX [IX_ChatMessages_UserId_CreatedAt] ON [ChatMessages] ([UserId], [CreatedAt]);
                    END
                    """);
            }
            await DbSeeder.SeedAsync(db, hasher, logger);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database auto-migration/seeding failed on startup. Check DefaultConnection and database availability.");
        }
    }
}

app.UseForwardedHeaders();
app.Use(async (context, next) =>
{
    context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
    context.Response.Headers.TryAdd("X-Frame-Options", "SAMEORIGIN");
    context.Response.Headers.TryAdd("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.TryAdd("Permissions-Policy", "camera=(), microphone=(), geolocation=()");
    await next();
});
app.UseMiddleware<GlobalExceptionMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Error/{0}");

// Ensure Vietnamese culture defaults for formatting while keeping invariant parsing where needed
var viCulture = new CultureInfo("vi-VN");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(viCulture),
    SupportedCultures = [viCulture],
    SupportedUICultures = [viCulture]
});

app.UseStaticFiles();
app.UseRouting();

app.UseRateLimiter();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");

// Admin Area routes
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

// Default MVC route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
