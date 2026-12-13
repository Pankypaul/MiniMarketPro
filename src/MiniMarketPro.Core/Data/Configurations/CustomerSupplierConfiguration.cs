using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniMarketPro.Models;

namespace MiniMarketPro.Data.Configurations;

/// <summary>Configuración de la entidad Cliente.</summary>
public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).IsRequired().HasMaxLength(150);
        builder.Property(c => c.Rut).HasMaxLength(12);
        builder.Property(c => c.Phone).HasMaxLength(30);
        builder.Property(c => c.Email).HasMaxLength(120);
        builder.Property(c => c.Address).HasMaxLength(250);
        builder.Property(c => c.Notes).HasMaxLength(300);
        builder.Property(c => c.CreatedAt).IsRequired();

        builder.HasIndex(c => c.Name);
    }
}

/// <summary>Configuración de la entidad Proveedor.</summary>
public class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("Suppliers");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name).IsRequired().HasMaxLength(150);
        builder.Property(s => s.Company).HasMaxLength(150);
        builder.Property(s => s.Phone).HasMaxLength(30);
        builder.Property(s => s.Email).HasMaxLength(120);
        builder.Property(s => s.Address).HasMaxLength(250);
        builder.Property(s => s.Notes).HasMaxLength(300);
        builder.Property(s => s.CreatedAt).IsRequired();

        builder.HasIndex(s => s.Name);
    }
}