using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Services;
using MiniMarketPro.ViewModels.Base;

namespace MiniMarketPro.ViewModels;

/// <summary>
/// ViewModel de la sección Clientes: listado, búsqueda y ABM.
/// </summary>
public partial class CustomersViewModel : ObservableObject, INavigableViewModel
{
    private readonly ICustomerService _customers;
    private readonly IDialogService _dialogs;

    public CustomersViewModel(ICustomerService customers, IDialogService dialogs)
    {
        _customers = customers;
        _dialogs = dialogs;
    }

    [ObservableProperty] private string _searchTerm = string.Empty;
    [ObservableProperty] private bool _onlyActive = true;

    public ObservableCollection<Customer> Customers { get; } = new();
    [ObservableProperty] private Customer? _selectedCustomer;
    [ObservableProperty] private int _resultCount;

    public bool CanManageSession => true;

    partial void OnOnlyActiveChanged(bool value) => SearchCommand.Execute(null);
    partial void OnSearchTermChanged(string value) => SearchCommand.Execute(null);

    [RelayCommand]
    private async Task SearchAsync()
    {
        var results = await _customers.GetCustomersAsync(SearchTerm, OnlyActive ? true : null);

        Customers.Clear();
        foreach (var c in results)
            Customers.Add(c);

        ResultCount = Customers.Count;
    }

    [RelayCommand]
    private async Task LoadedAsync() => await SearchAsync();

    public void OnNavigatedTo() => LoadedCommand.Execute(null);

    [RelayCommand]
    private async Task NewCustomerAsync() => await OpenEditorAsync(null);

    [RelayCommand]
    private async Task EditCustomerAsync()
    {
        if (SelectedCustomer is null)
        {
            _dialogs.ShowWarning("Selecciona un cliente de la lista.", "Clientes");
            return;
        }

        await OpenEditorAsync(SelectedCustomer);
    }

    private async Task OpenEditorAsync(Customer? customer)
    {
        var editor = new Views.CustomerEditorWindow(App.ServiceProvider!)
        {
        };

        editor.LoadCustomer(customer);
        if (Helpers.WindowHelper.ShowDialog(editor) == true)
            await SearchAsync();
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (SelectedCustomer is null)
        {
            _dialogs.ShowWarning("Selecciona el cliente que deseas eliminar.", "Clientes");
            return;
        }

        if (!_dialogs.Confirm($"¿Eliminar al cliente '{SelectedCustomer.Name}'?", "Confirmar eliminación"))
            return;

        if (await _customers.DeleteAsync(SelectedCustomer.Id))
        {
            _dialogs.ShowInfo("Cliente eliminado correctamente.", "Clientes");
            await SearchAsync();
        }
    }
}

/// <summary>
/// ViewModel de la sección Proveedores: listado, búsqueda y ABM.
/// </summary>
public partial class SuppliersViewModel : ObservableObject, INavigableViewModel
{
    private readonly ISupplierService _suppliers;
    private readonly IDialogService _dialogs;

    public SuppliersViewModel(ISupplierService suppliers, IDialogService dialogs)
    {
        _suppliers = suppliers;
        _dialogs = dialogs;
    }

    [ObservableProperty] private string _searchTerm = string.Empty;
    [ObservableProperty] private bool _onlyActive = true;

    public ObservableCollection<Supplier> Suppliers { get; } = new();
    [ObservableProperty] private Supplier? _selectedSupplier;
    [ObservableProperty] private int _resultCount;

    partial void OnOnlyActiveChanged(bool value) => SearchCommand.Execute(null);
    partial void OnSearchTermChanged(string value) => SearchCommand.Execute(null);

    [RelayCommand]
    private async Task SearchAsync()
    {
        var results = await _suppliers.GetSuppliersAsync(SearchTerm, OnlyActive ? true : null);

        Suppliers.Clear();
        foreach (var s in results)
            Suppliers.Add(s);

        ResultCount = Suppliers.Count;
    }

    [RelayCommand]
    private async Task LoadedAsync() => await SearchAsync();

    public void OnNavigatedTo() => LoadedCommand.Execute(null);

    [RelayCommand]
    private async Task NewSupplierAsync() => await OpenEditorAsync(null);

    [RelayCommand]
    private async Task EditSupplierAsync()
    {
        if (SelectedSupplier is null)
        {
            _dialogs.ShowWarning("Selecciona un proveedor de la lista.", "Proveedores");
            return;
        }

        await OpenEditorAsync(SelectedSupplier);
    }

    private async Task OpenEditorAsync(Supplier? supplier)
    {
        var editor = new Views.SupplierEditorWindow(App.ServiceProvider!)
        {
        };

        editor.LoadSupplier(supplier);
        if (Helpers.WindowHelper.ShowDialog(editor) == true)
            await SearchAsync();
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (SelectedSupplier is null)
        {
            _dialogs.ShowWarning("Selecciona el proveedor que deseas eliminar.", "Proveedores");
            return;
        }

        if (!_dialogs.Confirm($"¿Eliminar al proveedor '{SelectedSupplier.Name}'?", "Confirmar eliminación"))
            return;

        if (await _suppliers.DeleteAsync(SelectedSupplier.Id))
        {
            _dialogs.ShowInfo("Proveedor eliminado correctamente.", "Proveedores");
            await SearchAsync();
        }
    }
}