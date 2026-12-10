using CqrsDemo.Domain.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CqrsDemo.Infrastructure.Write.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(product => product.Id);

        builder.Property(product => product.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(product => product.Sku)
            .HasMaxLength(20)
            .IsRequired();

        // The database enforces SKU uniqueness too, not only the handler.
        builder.HasIndex(product => product.Sku).IsUnique();

        // SQLite has no real decimal type; this keeps the value exact instead of a double.
        builder.Property(product => product.Price)
            .HasColumnType("decimal(18,2)");

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(product => product.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
