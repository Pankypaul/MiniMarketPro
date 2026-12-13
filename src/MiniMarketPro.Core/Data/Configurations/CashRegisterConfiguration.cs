using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniMarketPro.Models;

namespace MiniMarketPro.Data.Configurations;

/// <summary>Configuración de la entidad Sesión de caja.</summary>
public class CashRegisterConfiguration : IEntityTypeConfiguration<CashRegister>
{
    public void Configure(EntityTypeBuilder<CashRegister> builder)
    {
        builder.ToTable("CashRegisters");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.OpenedAt).IsRequired();
        builder.Property(c => c.OpeningAmount).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(c => c.ClosingAmount).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(c => c.Status).HasConversion<int>().IsRequired();
        builder.Property(c => c.Notes).HasMaxLength(300);

        builder.HasOne(c => c.OpenedByUser)
            .WithMany()
            .HasForeignKey(c => c.OpenedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(c => c.ClosedByUser)
            .WithMany()
            .HasForeignKey(c => c.ClosedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(c => c.Status);
    }
}

/// <summary>Configuración de la entidad Movimiento de caja.</summary>
public class CashMovementConfiguration : IEntityTypeConfiguration<CashMovement>
{
    public void Configure(EntityTypeBuilder<CashMovement> builder)
    {
        builder.ToTable("CashMovements");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Type).HasConversion<int>().IsRequired();
        builder.Property(m => m.Amount).HasColumnType("TEXT").HasPrecision(18, 2);
        builder.Property(m => m.Reason).HasMaxLength(250);
        builder.Property(m => m.CreatedAt).IsRequired();

        builder.HasOne(m => m.CashRegister)
            .WithMany(c => c.Movements)
            .HasForeignKey(m => m.CashRegisterId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}