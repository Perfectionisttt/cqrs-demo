using CqrsDemo.Application.Products.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CqrsDemo.Infrastructure.Write.Configurations;

public sealed class ProductReadModelConfiguration : IEntityTypeConfiguration<ProductReadModel>
{
    public void Configure(EntityTypeBuilder<ProductReadModel> builder)
    {
        builder.ToTable("ProductReadModels");
        builder.HasKey(readModel => readModel.Id);

        builder.Property(readModel => readModel.Name).HasMaxLength(100).IsRequired();
        builder.Property(readModel => readModel.Sku).HasMaxLength(20).IsRequired();
        builder.Property(readModel => readModel.CategoryName).HasMaxLength(50).IsRequired();
        builder.Property(readModel => readModel.Price).HasColumnType("decimal(18,2)");

        // Stored as text ("InStock") so you can read the table in a SQLite viewer.
        builder.Property(readModel => readModel.StockStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        // Indexes that the list queries actually use.
        builder.HasIndex(readModel => readModel.Sku).IsUnique();
        builder.HasIndex(readModel => readModel.CategoryId);
    }
}
