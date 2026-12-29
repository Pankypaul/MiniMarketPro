using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Services;
using MiniMarketPro.ViewModels.Base;

namespace MiniMarketPro.ViewModels;

/// <summary>
/// ViewModel de la sección Compras: registro de compras a proveedores e historial.
/// </summary>
public partial class PurchasesViewModel : ObservableObject, INavigableViewModel
{
    private readonly IPurchaseService _purchases;
    private readonly ISupplierService _suppliers;
    private readonly IProductService _products;
    private readonly IDialogService _dialogs;
    private readonly ILogService _log;

    public PurchasesViewModel(
        IPurchaseService purchases,
        ISupplierService suppliers,
        IProductService products,
        IDialogService dialogs,
        ILogService log)
    {
        _purchases = purchases;
        _suppliers = suppliers;
        _products = products;
        _dialogs = dialogs;
        _log = log;
    }

    // ==================== Filtros ====================
    [ObservableProperty] private DateTime _fromDate = DateTime.Now.AddMonths(-1);
    [ObservableProperty] private DateTime _toDate = DateTime.Now;
    [ObservableProperty] private Supplier? _selectedSupplier;
    [ObservableProperty] private string _searchTerm = string.Empty;

    public ObservableCollection<Supplier> Suppliers { get; } = new();

    // ==================== Resultados ====================
    public ObservableCollection<Purchase> Purchases { get; } = new();
    [ObservableProperty] private Purchase? _selectedPurchase;
    [ObservableProperty] private int _resultCount;
    [ObservableProperty] private decimal _totalAmount;

    partial void OnSelectedSupplierChanged(Supplier? value) => SearchCommand.Execute(null);

    /// <summary>Filtra en vivo al cambiar la fecha «desde».</summary>
    partial void OnFromDateChanged(DateTime value) => SearchCommand.Execute(null);

    /// <summary>Filtra en vivo al cambiar la fecha «hasta».</summary>
    partial void OnToDateChanged(DateTime value) => SearchCommand.Execute(null);

    /// <summary>Filtra en vivo mientras se escribe en el buscador.</summary>
    partial void OnSearchTermChanged(string value) => SearchCommand.Execute(null);

    [RelayCommand]
    private async Task LoadedAsync()
    {
        Suppliers.Clear();
        Suppliers.Add(new Supplier { Id = 0, Name = "(Todos los proveedores)" });

        foreach (var s in await _suppliers.GetSuppliersAsync(null, true))
            Suppliers.Add(s);

        SelectedSupplier = Suppliers.FirstOrDefault();
        await SearchAsync();
    }

    public void OnNavigatedTo() => LoadedCommand.Execute(null);

    [RelayCommand]
    private async Task SearchAsync()
    {
        var results = await _purchases.GetHistoryAsync(
            FromDate, ToDate,
            SelectedSupplier?.Id is > 0 ? SelectedSupplier.Id : null,
            SearchTerm);

        Purchases.Clear();
        foreach (var p in results)
            Purchases.Add(p);

        ResultCount = Purchases.Count;
        TotalAmount = Purchases.Sum(p => p.Total);
    }

    [RelayCommand]
    private async Task NewPurchaseAsync()
    {
        var editor = new Views.PurchaseEditorWindow(App.ServiceProvider!)
        {
        };

        if (Helpers.WindowHelper.ShowDialog(editor) == true)
            await SearchAsync();
    }

    [RelayCommand]
    private async Task ViewDetailAsync()
    {
        if (SelectedPurchase is null)
        {
            _dialogs.ShowWarning("Selecciona una compra del historial.", "Compras");
            return;
        }

        var full = await _purchases.GetWithItemsAsync(SelectedPurchase.Id);
        if (full is null) return;

        // Ventana de detalle con diseño propio (más clara que un cuadro de texto).
        Helpers.WindowHelper.ShowDialog(new Views.PurchaseDetailWindow(full));
    }
}

/// <summary>
/// ViewModel de administración de usuarios (solo administradores).
/// </summary>
public partial class UsersViewModel : ObservableObject, INavigableViewModel
{
    private readonly IAuthService _auth;
    private readonly IDialogService _dialogs;
    private readonly ILogService _log;

    public UsersViewModel(IAuthService auth, IDialogService dialogs, ILogService log)
    {
        _auth = auth;
        _dialogs = dialogs;
        _log = log;
    }

    public ObservableCollection<User> Users { get; } = new();
    [ObservableProperty] private User? _selectedUser;

    [RelayCommand]
    private async Task LoadedAsync() => await LoadAsync();

    public void OnNavigatedTo() => LoadedCommand.Execute(null);

    [RelayCommand]
    private async Task LoadAsync()
    {
        Users.Clear();
        foreach (var u in await _auth.GetUsersAsync())
            Users.Add(u);
    }

    [RelayCommand]
    private async Task NewUserAsync()
    {
        var editor = new Views.UserEditorWindow(App.ServiceProvider!)
        {
        };

        editor.LoadUser(null);
        if (Helpers.WindowHelper.ShowDialog(editor) == true)
            await LoadAsync();
    }

    [RelayCommand]
    private async Task EditUserAsync()
    {
        if (SelectedUser is null)
        {
            _dialogs.ShowWarning("Selecciona un usuario de la lista.", "Usuarios");
            return;
        }

        var editor = new Views.UserEditorWindow(App.ServiceProvider!)
        {
        };

        editor.LoadUser(SelectedUser);
        if (Helpers.WindowHelper.ShowDialog(editor) == true)
            await LoadAsync();
    }

    [RelayCommand]
    private async Task DeleteUserAsync()
    {
        if (SelectedUser is null)
        {
            _dialogs.ShowWarning("Selecciona el usuario que deseas eliminar.", "Usuarios");
            return;
        }

        if (SelectedUser.Id == Helpers.SessionContext.Instance.CurrentUser?.Id)
        {
            _dialogs.ShowError("No puedes eliminar tu propio usuario mientras tienes la sesión abierta.", "Usuarios");
            return;
        }

        if (!_dialogs.Confirm($"¿Eliminar al usuario '{SelectedUser.Username}'?", "Confirmar eliminación"))
            return;

        if (await _auth.DeleteUserAsync(SelectedUser.Id))
        {
            _dialogs.ShowInfo("Usuario eliminado correctamente.", "Usuarios");
            await LoadAsync();
        }
        else
        {
            _dialogs.ShowError("No se pudo eliminar el usuario.", "Usuarios");
        }
    }

    [RelayCommand]
    private async Task ToggleUserActiveAsync()
    {
        if (SelectedUser is null)
        {
            _dialogs.ShowWarning("Selecciona un usuario de la lista.", "Usuarios");
            return;
        }

        SelectedUser.IsActive = !SelectedUser.IsActive;

        if (await _auth.UpdateUserAsync(SelectedUser))
        {
            _dialogs.ShowInfo($"Usuario {(SelectedUser.IsActive ? "activado" : "desactivado")} correctamente.", "Usuarios");
            await LoadAsync();
        }
        else
        {
            // Revert the change if the update failed
            SelectedUser.IsActive = !SelectedUser.IsActive;
            _dialogs.ShowError("No se pudo actualizar el estado del usuario.", "Usuarios");
        }
    }
}