using Microsoft.EntityFrameworkCore;
using OrderInventory.Api.Domain;

namespace OrderInventory.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Product
        b.Entity<Product>(e =>
        {
            e.HasIndex(x => x.Sku).IsUnique();
            e.Property(x => x.Price).HasPrecision(18, 2);

            // Map to PostgreSQL system column "xmin" (no extra column will be created)
            e.Property(p => p.Version)
             .HasColumnName("xmin")
             .IsConcurrencyToken()
             .ValueGeneratedOnAddOrUpdate();
        });

        // Order / OrderItem
        b.Entity<Order>(e =>
        {
            e.Property(x => x.Total).HasPrecision(18, 2);
            e.HasMany(x => x.Items).WithOne(i => i.Order).HasForeignKey(i => i.OrderId);
        });

        b.Entity<OrderItem>(e =>
        {
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
        });

        // InventoryTransaction
        b.Entity<InventoryTransaction>(e =>
        {
            e.HasIndex(x => new { x.ProductId, x.CreatedAtUtc });
        });

        // Idempotency
        b.Entity<IdempotencyRecord>(e =>
        {
            e.HasIndex(x => new { x.Key, x.Route }).IsUnique();
        });
    }
}
