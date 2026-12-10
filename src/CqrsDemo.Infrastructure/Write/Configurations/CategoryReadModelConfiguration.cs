using CqrsDemo.Application.Products.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CqrsDemo.Infrastructure.Write.Configurations;

public sealed class CategoryReadModelConfiguration : IEntityTypeConfiguration<CategoryReadModel>
{
    public void Configure(EntityTypeBuilder<CategoryReadModel> builder)
    {
        builder.ToTable("CategoryReadModels");
        builder.HasKey(readModel => readModel.Id);
        builder.Property(readModel => readModel.Name).HasMaxLength(50).IsRequired();
    }
}
