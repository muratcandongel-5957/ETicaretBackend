using ECommerce.Domain.Entities;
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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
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
