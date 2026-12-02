using ECommerce.Domain.Entities;
using ECommerce.Persistence.Services;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Persistence.Contexts;

/// <summary>
/// EF Core eşlemeleri dış katmanda tutar. Domain sınıfları PostgreSQL tablo adlarını bilmez.
/// </summary>
public sealed class ECommerceDbContext(DbContextOptions<ECommerceDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<FileRecord> Files => Set<FileRecord>();

    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Basket> Baskets => Set<Basket>();
    public DbSet<BasketItem> BasketItems => Set<BasketItem>();
    public DbSet<QueuedMail> MailQueue => Set<QueuedMail>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<QueuedMail>(mail =>
        {
            mail.ToTable("mail_queue");
            mail.Property(item => item.Recipient).HasMaxLength(254);
            mail.Property(item => item.Subject).HasMaxLength(200);
            mail.HasIndex(item => item.NextAttemptAt);
        });
        // Identity kendi migration'larıyla yönetilir. Ticaret modeli yalnızca hesabın anahtarını referans alır.
        modelBuilder.SharedTypeEntity<Dictionary<string, object>>("IdentityAccount", account =>
        {
            account.ToTable("AspNetUsers", table => table.ExcludeFromMigrations());
            account.IndexerProperty<Guid>("Id");
            account.HasKey("Id");
        });
        modelBuilder.Entity<Basket>(basket =>
        {
            basket.ToTable("baskets");
            basket.HasKey(b => b.Id);
            basket.Property(b => b.Id).HasColumnName("id").ValueGeneratedNever();
            basket.Property(b => b.UserId).HasColumnName("user_id");
            basket.Property(b => b.CreatedDate).HasColumnName("created_date");
            basket.Property(b => b.UpdatedDate).HasColumnName("updated_date");
            basket.Property(b => b.CheckedOutAt).HasColumnName("checked_out_at");
            basket.HasIndex(b => b.UserId).IsUnique().HasFilter("checked_out_at IS NULL");
            basket.HasOne("IdentityAccount", navigationName: null).WithMany().HasForeignKey(nameof(Basket.UserId))
                .OnDelete(DeleteBehavior.Restrict);
            basket.HasMany(b => b.Items).WithOne().HasForeignKey(item => item.BasketId);
        });
        modelBuilder.Entity<BasketItem>(item =>
        {
            item.ToTable("basket_items", table => table.HasCheckConstraint("CK_basket_items_quantity", "quantity > 0"));
            item.HasKey(i => i.Id);
            item.Property(i => i.Id).HasColumnName("id").ValueGeneratedNever();
            item.Property(i => i.BasketId).HasColumnName("basket_id");
            item.Property(i => i.ProductId).HasColumnName("product_id");
            item.Property(i => i.Quantity).HasColumnName("quantity");
            item.Property(i => i.CreatedDate).HasColumnName("created_date");
            item.Property(i => i.UpdatedDate).HasColumnName("updated_date");
            item.HasIndex(i => new { i.BasketId, i.ProductId }).IsUnique();
            item.HasOne(i => i.Product).WithMany().HasForeignKey(i => i.ProductId);
        });
        modelBuilder.Entity<OrderLine>(line =>
        {
            line.ToTable("order_lines", table => table.HasCheckConstraint("CK_order_lines_values",
                "quantity > 0 AND unit_price >= 0"));
            line.HasKey(l => new { l.OrderId, l.ProductId });
            line.Property(l => l.OrderId).HasColumnName("order_id");
            line.Property(l => l.ProductId).HasColumnName("product_id");
            line.Property(l => l.ProductName).HasColumnName("product_name").IsRequired();
            line.Property(l => l.Quantity).HasColumnName("quantity");
            line.Property(l => l.UnitPrice).HasColumnName("unit_price");
        });

        modelBuilder.Entity<Product>(product =>
        {
            // Mevcut products tablosunun adlarını koruyarak kayıtları migration sırasında saklarız.
            product.ToTable("products");
            product.HasKey(p => p.Id);
            product.Property(p => p.Id).HasColumnName("id").ValueGeneratedNever();
            product.Property(p => p.Name).HasColumnName("name").IsRequired();
            product.Property(p => p.Stock).HasColumnName("stock");
            product.Property(p => p.Price).HasColumnName("price");
            product.Property(p => p.CreatedDate).HasColumnName("created_date");
            product.Property(p => p.UpdatedDate).HasColumnName("updated_date");
        });

        modelBuilder.Entity<Customer>(customer =>
        {
            customer.ToTable("customers");
            customer.HasKey(c => c.Id);
            customer.Property(c => c.Id).HasColumnName("id").ValueGeneratedNever();
            customer.Property(c => c.Name).HasColumnName("name").IsRequired();
            customer.Property(c => c.UserId).HasColumnName("user_id");
            customer.HasIndex(c => c.UserId).IsUnique();
            customer.HasOne("IdentityAccount", navigationName: null).WithMany().HasForeignKey(nameof(Customer.UserId))
                .OnDelete(DeleteBehavior.SetNull);
            customer.Property(c => c.CreatedDate).HasColumnName("created_date");
            customer.Property(c => c.UpdatedDate).HasColumnName("updated_date");
        });

        modelBuilder.Entity<FileRecord>(file =>
        {
            file.ToTable("files", table => table.HasCheckConstraint(
                "CK_files_product_image_owner",
                "file_type <> 'ProductImage' OR product_id IS NOT NULL"));
            file.HasKey(f => f.Id);
            file.Property(f => f.Id).HasColumnName("id").ValueGeneratedNever();
            file.Property(f => f.FileName).HasColumnName("file_name").IsRequired();
            file.Property(f => f.Path).HasColumnName("path").IsRequired();
            file.Property(f => f.SizeBytes).HasColumnName("size_bytes");
            file.Property(f => f.ContentType).HasColumnName("content_type").IsRequired();
            file.Property(f => f.CreatedDate).HasColumnName("created_date");
            file.Property(f => f.UpdatedDate).HasColumnName("updated_date");
            file.HasIndex(f => new { f.Path, f.FileName }).IsUnique();
            file.HasDiscriminator<string>("file_type")
                .HasValue<ProductImage>("ProductImage")
                .HasValue<PdfFile>("PdfFile")
                .HasValue<Mp4File>("Mp4File");
        });

        modelBuilder.Entity<ProductImage>(image =>
        {
            image.Property(i => i.ProductId).HasColumnName("product_id");
            image.HasOne(i => i.Product)
                .WithMany(product => product.Images)
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Order>(order =>
        {
            order.ToTable("orders");
            order.HasKey(o => o.Id);
            order.Property(o => o.Id).HasColumnName("id").ValueGeneratedNever();
            order.Property(o => o.CustomerId).HasColumnName("customer_id");
            order.Property(o => o.BasketId).HasColumnName("basket_id");
            order.Property(o => o.CompletedAt).HasColumnName("completed_at");
            order.HasOne<Basket>().WithOne().HasForeignKey<Order>(o => o.BasketId)
                .OnDelete(DeleteBehavior.Restrict);
            order.HasMany(o => o.Lines).WithOne().HasForeignKey(l => l.OrderId);
            order.Property(o => o.Description).HasColumnName("description").IsRequired();
            order.Property(o => o.Address).HasColumnName("address").IsRequired();
            order.Property(o => o.CreatedDate).HasColumnName("created_date");
            order.Property(o => o.UpdatedDate).HasColumnName("updated_date");
            order.HasOne(o => o.Customer)
                .WithMany(c => c.Orders)
                .HasForeignKey(o => o.CustomerId);
        });

        // EF, iki koleksiyon navigasyonundan ayrı bir Domain sınıfı olmadan ara tablo üretir.
        modelBuilder.Entity<Order>()
            .HasMany(o => o.Products)
            .WithMany(p => p.Orders)
            .UsingEntity<Dictionary<string, object>>(
                "order_products",
                right => right.HasOne<Product>().WithMany().HasForeignKey("product_id"),
                left => left.HasOne<Order>().WithMany().HasForeignKey("order_id"),
                join =>
                {
                    join.ToTable("order_products");
                    join.HasKey("order_id", "product_id");
                });
    }
}
