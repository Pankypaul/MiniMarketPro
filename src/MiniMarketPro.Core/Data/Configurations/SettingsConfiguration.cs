using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniMarketPro.Models;

namespace MiniMarketPro.Data.Configurations;

/// <summary>Configuración de la entidad Configuración del negocio (registro único).</summary>
public class BusinessSettingsConfiguration : IEntityTypeConfiguration<BusinessSettings>
{
    public void Configure(EntityTypeBuilder<BusinessSettings> builder)
    {
        builder.ToTable("BusinessSettings");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.BusinessName).IsRequired().HasMaxLength(150);
        builder.Property(s => s.LogoPath).HasMaxLength(300);
        builder.Property(s => s.Address).HasMaxLength(250);
        builder.Property(s => s.Phone).HasMaxLength(30);
        builder.Property(s => s.Email).HasMaxLength(120);
        builder.Property(s => s.Rut).HasMaxLength(12);
        builder.Property(s => s.CurrencySymbol).IsRequired().HasMaxLength(5);
        builder.Property(s => s.Culture).IsRequired().HasMaxLength(10);
        builder.Property(s => s.DefaultTaxRate).HasColumnType("TEXT").HasPrecision(9, 2);
        builder.Property(s => s.TicketFooter).HasMaxLength(200);
        builder.Property(s => s.Theme).HasConversion<int>().IsRequired();
        builder.Property(s => s.PrinterName).HasMaxLength(150);
        builder.Property(s => s.BackupPath).HasMaxLength(300);

        // Registro único con Id fijo = 1
        builder.HasData(new BusinessSettings
        {
            Id = BusinessSettings.SingletonId,
            BusinessName = "Mi Minimarket"
        });
    }
}

/// <summary>Configuración de la entidad Log de auditoría.</summary>
public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Timestamp).IsRequired();
        builder.Property(l => l.Level).HasConversion<int>().IsRequired();
        builder.Property(l => l.User).HasMaxLength(120);
        builder.Property(l => l.Action).IsRequired().HasMaxLength(120);
        builder.Property(l => l.Message).IsRequired().HasMaxLength(500);
        builder.Property(l => l.Exception).HasMaxLength(2000);

        builder.HasIndex(l => l.Timestamp);
    }
}