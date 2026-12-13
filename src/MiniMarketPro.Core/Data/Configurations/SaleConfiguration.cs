using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniMarketPro.Models;

namespace MiniMarketPro.Data.Configurations;

/// <summary>Configuración de la entidad Venta.</summary>
public class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    public void Configure(EntityTypeBuilder<Sale> builder)
    {
        builder.ToTable("Sales");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Number).IsRequired().HasMaxLength(20);
        builder.Property(s => s.Date).IsRequired();
        builder.Property(s => s.Subtotal).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(s => s.Discount).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(s => s.TaxTotal).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(s => s.Total).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(s => s.AmountPaid).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(s => s.Change).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(s => s.Profit).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(s => s.PaymentMethod).HasConversion<int>().IsRequired();
        builder.Property(s => s.Status).HasConversion<int>().IsRequired();
        builder.Property(s => s.Notes).HasMaxLength(300);

        builder.HasIndex(s => s.Number).IsUnique();
        builder.HasIndex(s => s.Date);

        builder.HasOne(s => s.User)
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(s => s.Customer)
            .WithMany(c => c.Sales)
            .HasForeignKey(s => s.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

/// <summary>Configuración de la entidad Línea de venta.</summary>
public class SaleItemConfiguration : IEntityTypeConfiguration<SaleItem>
{
    public void Configure(EntityTypeBuilder<SaleItem> builder)
    {
        builder.ToTable("SaleItems");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Description).IsRequired().HasMaxLength(150);
        builder.Property(i => i.Quantity).IsRequired();
        builder.Property(i => i.UnitPrice).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(i => i.UnitCost).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(i => i.LineDiscount).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(i => i.LineTotal).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(i => i.LineProfit).HasColumnType("TEXT").HasPrecision(18, 2);

        builder.HasOne(i => i.Sale)
            .WithMany(s => s.Items)
            .HasForeignKey(i => i.SaleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(i => i.Product)
            .WithMany()
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}