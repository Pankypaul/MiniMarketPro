using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniMarketPro.Models;

namespace MiniMarketPro.Data.Configurations;

/// <summary>Configuración de la entidad Compra.</summary>
public class PurchaseConfiguration : IEntityTypeConfiguration<Purchase>
{
    public void Configure(EntityTypeBuilder<Purchase> builder)
    {
        builder.ToTable("Purchases");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Number).IsRequired().HasMaxLength(20);
        builder.Property(p => p.Date).IsRequired();
        builder.Property(p => p.InvoiceNumber).HasMaxLength(60);
        builder.Property(p => p.Subtotal).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(p => p.Total).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(p => p.Notes).HasMaxLength(300);

        builder.HasIndex(p => p.Number).IsUnique();

        builder.HasOne(p => p.Supplier)
            .WithMany(s => s.Purchases)
            .HasForeignKey(p => p.SupplierId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(p => p.User)
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

/// <summary>Configuración de la entidad Línea de compra.</summary>
public class PurchaseItemConfiguration : IEntityTypeConfiguration<PurchaseItem>
{
    public void Configure(EntityTypeBuilder<PurchaseItem> builder)
    {
        builder.ToTable("PurchaseItems");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Description).IsRequired().HasMaxLength(150);
        builder.Property(i => i.Note).HasMaxLength(250);
        builder.Property(i => i.Quantity).IsRequired();
        builder.Property(i => i.UnitCost).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(i => i.LineTotal).HasColumnType("TEXT").HasPrecision(18, 2);

        builder.HasOne(i => i.Purchase)
            .WithMany(p => p.Items)
            .HasForeignKey(i => i.PurchaseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.Product)
            .WithMany()
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}