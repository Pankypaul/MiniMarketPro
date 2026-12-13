using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniMarketPro.Models;

namespace MiniMarketPro.Data.Configurations;

/// <summary>Configuración de la entidad Categoría.</summary>
public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Name).IsRequired().HasMaxLength(80);
        builder.Property(c => c.Description).HasMaxLength(250);

        builder.HasIndex(c => c.Name);
    }
}

/// <summary>Configuración de la entidad Producto.</summary>
public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Code).IsRequired().HasMaxLength(40);
        builder.Property(p => p.Barcode).HasMaxLength(60);
        builder.Property(p => p.Name).IsRequired().HasMaxLength(150);
        builder.Property(p => p.Brand).HasMaxLength(80);
        builder.Property(p => p.PurchasePrice).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(p => p.SalePrice).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(p => p.Stock).IsRequired();
        builder.Property(p => p.MinStock).IsRequired().HasDefaultValue(5);
        builder.Property(p => p.TaxRate).HasColumnType("TEXT").HasPrecision(9, 2);
        builder.Property(p => p.ImagePath).HasMaxLength(300);
        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.UpdatedAt).IsRequired();

        builder.HasIndex(p => p.Code).IsUnique();
        builder.HasIndex(p => p.Barcode);
        builder.HasIndex(p => p.Name);

        // Relación con Categoría (al eliminar la categoría, el producto queda sin categoría)
        builder.HasOne(p => p.Category)
            .WithMany()
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}