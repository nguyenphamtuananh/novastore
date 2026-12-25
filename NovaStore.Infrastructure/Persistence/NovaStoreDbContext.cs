using Microsoft.EntityFrameworkCore;
using NovaStore.Domain.Entities;

namespace NovaStore.Infrastructure.Persistence;

public class NovaStoreDbContext(DbContextOptions<NovaStoreDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<NewsletterSubscriber> NewsletterSubscribers => Set<NewsletterSubscriber>();
    public DbSet<EmailCampaign> EmailCampaigns => Set<EmailCampaign>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NovaStoreDbContext).Assembly);

        if (Database.IsSqlite() || Database.IsNpgsql())
        {
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.GetDefaultValueSql() == "GETUTCDATE()")
                    {
                        property.SetDefaultValueSql("CURRENT_TIMESTAMP");
                    }
                }
            }
        }

        if (Database.IsNpgsql())
        {
            modelBuilder.Entity<Product>().ToTable("Products", t =>
                t.HasCheckConstraint("CK_Products_DiscountPercent", "\"DiscountPercent\" >= 0 AND \"DiscountPercent\" <= 90"));
        }
    }
}
