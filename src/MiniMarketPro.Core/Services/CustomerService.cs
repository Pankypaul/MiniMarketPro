using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Repositories;

namespace MiniMarketPro.Services;

/// <summary>
/// Servicio de gestión de clientes.
/// </summary>
public interface ICustomerService
{
    Task<IReadOnlyList<Customer>> GetCustomersAsync(string? term, bool? onlyActive, CancellationToken ct = default);
    Task<Customer?> GetWithSalesAsync(int id, CancellationToken ct = default);
    Task<Customer> CreateAsync(Customer customer, CancellationToken ct = default);
    Task<bool> UpdateAsync(Customer customer, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
    Task<decimal> GetTotalPurchasedAsync(int customerId, CancellationToken ct = default);
}

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _repo;
    private readonly ILogService _log;

    public CustomerService(ICustomerRepository repo, ILogService log)
    {
        _repo = repo;
        _log = log;
    }

    public async Task<IReadOnlyList<Customer>> GetCustomersAsync(string? term, bool? onlyActive, CancellationToken ct = default)
        => await _repo.SearchAsync(term, onlyActive, ct);

    public async Task<Customer?> GetWithSalesAsync(int id, CancellationToken ct = default)
        => await _repo.GetWithSalesAsync(id, ct);

    public async Task<Customer> CreateAsync(Customer customer, CancellationToken ct = default)
    {
        customer.CreatedAt = DateTime.Now;

        // Normaliza el RUT si viene informado
        if (!string.IsNullOrWhiteSpace(customer.Rut))
            customer.Rut = RutValidator.Format(customer.Rut);

        await _repo.AddAsync(customer, ct);
        _log.Info("Clientes", $"Cliente '{customer.Name}' creado.");
        return customer;
    }

    public async Task<bool> UpdateAsync(Customer customer, CancellationToken ct = default)
    {
        var existing = await _repo.GetByIdAsync(customer.Id, ct);
        if (existing is null) return false;

        existing.Name = customer.Name;
        existing.Rut = customer.Rut;
        existing.Phone = customer.Phone;
        existing.Email = customer.Email;
        existing.Address = customer.Address;
        existing.Notes = customer.Notes;
        existing.IsActive = customer.IsActive;

        _repo.Update(existing);
        await _repo.SaveChangesAsync(ct);

        _log.Info("Clientes", $"Cliente '{existing.Name}' actualizado.");
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var customer = await _repo.GetByIdAsync(id, ct);
        if (customer is null) return false;

        _repo.Remove(customer);
        await _repo.SaveChangesAsync(ct);

        _log.Info("Clientes", $"Cliente '{customer.Name}' eliminado.");
        return true;
    }

    public async Task<decimal> GetTotalPurchasedAsync(int customerId, CancellationToken ct = default)
        => await _repo.GetTotalPurchasedAsync(customerId, ct);
}

/// <summary>
/// Servicio de gestión de proveedores.
/// </summary>
public interface ISupplierService
{
    Task<IReadOnlyList<Supplier>> GetSuppliersAsync(string? term, bool? onlyActive, CancellationToken ct = default);
    Task<Supplier?> GetWithPurchasesAsync(int id, CancellationToken ct = default);
    Task<Supplier> CreateAsync(Supplier supplier, CancellationToken ct = default);
    Task<bool> UpdateAsync(Supplier supplier, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}

public class SupplierService : ISupplierService
{
    private readonly ISupplierRepository _repo;
    private readonly ILogService _log;

    public SupplierService(ISupplierRepository repo, ILogService log)
    {
        _repo = repo;
        _log = log;
    }

    public async Task<IReadOnlyList<Supplier>> GetSuppliersAsync(string? term, bool? onlyActive, CancellationToken ct = default)
        => await _repo.SearchAsync(term, onlyActive, ct);

    public async Task<Supplier?> GetWithPurchasesAsync(int id, CancellationToken ct = default)
        => await _repo.GetWithPurchasesAsync(id, ct);

    public async Task<Supplier> CreateAsync(Supplier supplier, CancellationToken ct = default)
    {
        supplier.CreatedAt = DateTime.Now;

        await _repo.AddAsync(supplier, ct);
        _log.Info("Proveedores", $"Proveedor '{supplier.Name}' creado.");
        return supplier;
    }

    public async Task<bool> UpdateAsync(Supplier supplier, CancellationToken ct = default)
    {
        var existing = await _repo.GetByIdAsync(supplier.Id, ct);
        if (existing is null) return false;

        existing.Name = supplier.Name;
        existing.Company = supplier.Company;
        existing.Phone = supplier.Phone;
        existing.Email = supplier.Email;
        existing.Address = supplier.Address;
        existing.Notes = supplier.Notes;
        existing.IsActive = supplier.IsActive;

        _repo.Update(existing);
        await _repo.SaveChangesAsync(ct);

        _log.Info("Proveedores", $"Proveedor '{existing.Name}' actualizado.");
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var supplier = await _repo.GetByIdAsync(id, ct);
        if (supplier is null) return false;

        _repo.Remove(supplier);
        await _repo.SaveChangesAsync(ct);

        _log.Info("Proveedores", $"Proveedor '{supplier.Name}' eliminado.");
        return true;
    }
}