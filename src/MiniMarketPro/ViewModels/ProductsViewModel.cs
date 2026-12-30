using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Services;
using MiniMarketPro.ViewModels.Base;

namespace MiniMarketPro.ViewModels;

/// <summary>
/// ViewModel de inventario: listado, búsqueda, filtros y CRUD de productos.
/// </summary>
public partial class ProductsViewModel : ObservableObject, INavigableViewModel
{
    private readonly IProductService _products;
    private readonly IDialogService _dialogs;
    private readonly IExcelService _excel;
    private readonly IPdfService _pdf;
    private readonly ILogService _log;

    // Rol actual del usuario logueado
    private readonly string _userRole;

    public ProductsViewModel(
        IProductService products,
        IDialogService dialogs,
        IExcelService excel,
        IPdfService pdf,
        ILogService log)
    {
        _products = products;
        _dialogs = dialogs;
        _excel = excel;
        _pdf = pdf;
        _log = log;

        // Obtener el rol del usuario logueado
        _userRole = SessionContext.Instance.RoleName ?? "Administrador";
    }

    // ==================== Filtros ====================
    [ObservableProperty] private string _searchTerm = string.Empty;
    [ObservableProperty] private Category? _selectedCategory;
    [ObservableProperty] private bool _onlyActive = false;

    public ObservableCollection<Product> Products { get; } = new();
    public ObservableCollection<Category> Categories { get; } = new();

    [ObservableProperty] private Product? _selectedProduct;
    [ObservableProperty] private int _resultCount;
    [ObservableProperty] private bool _showOnlyLowStock = false;

    // Permisos (inyectados desde la sesión)
    public bool CanManageInventory => Helpers.SessionContext.Instance.CanManageInventory;
    public bool CanDeleteProducts => Helpers.SessionContext.Instance.CanDeleteProducts;

    partial void OnSelectedCategoryChanged(Category? value) => SearchCommand.Execute(null);

    partial void OnOnlyActiveChanged(bool value)
    {
        OnPropertyChanged(nameof(HasActiveQuickFilters));
        SearchCommand.Execute(null);
    }

    partial void OnShowOnlyLowStockChanged(bool value)
    {
        OnPropertyChanged(nameof(HasActiveQuickFilters));
        SearchCommand.Execute(null);
    }

    /// <summary>Hay al menos un filtro rápido marcado (resalta el botón «Filtros»).</summary>
    public bool HasActiveQuickFilters => OnlyActive || ShowOnlyLowStock;

    /// <summary>Indica si el usuario actual es Cajero.</summary>
    public bool IsCajero => _userRole == "Cajero";

    /// <summary>
    /// Búsqueda en vivo: filtra mientras el usuario escribe (sin pulsar «Buscar»).
    /// </summary>
    partial void OnSearchTermChanged(string value) => SearchCommand.Execute(null);

    [RelayCommand]
    private async Task SearchAsync()
    {
        // El ítem "(Todas las categorías)" tiene Id = 0: no debe filtrar.
        int? categoryId = SelectedCategory is { Id: > 0 } ? SelectedCategory.Id : null;

        var results = await _products.GetInventoryAsync(
            SearchTerm, categoryId, OnlyActive ? true : null);

        var filtered = ShowOnlyLowStock
            ? results.Where(p => p.IsLowStock)
            : results;

        // Para Cajero: primero sin stock (0), luego bajo stock, luego el resto.
        // Para Admin: se mantiene el orden normal (por nombre).
        var ordered = IsCajero
            ? filtered
                .OrderBy(p => p.Stock <= 0 ? 0 : (p.IsLowStock ? 1 : 2))
                .ThenBy(p => p.Name)
            : filtered.OrderBy(p => p.Name);

        Products.Clear();
        foreach (var p in ordered)
            Products.Add(p);

        ResultCount = Products.Count;
    }

    [RelayCommand]
    private async Task LoadCategoriesAsync()
    {
        Categories.Clear();
        var categories = await _products.GetCategoriesAsync();
        Categories.Add(new Category { Id = 0, Name = "(Todas las categorías)" });

        foreach (var c in categories)
            Categories.Add(c);

        if (SelectedCategory is null)
            SelectedCategory = Categories.FirstOrDefault();
    }

    [RelayCommand]
    private async Task LoadedAsync()
    {
        await LoadCategoriesAsync();
        await SearchAsync();
    }

    public void OnNavigatedTo() => LoadedCommand.Execute(null);

    [RelayCommand]
    private void NewProduct()
    {
        if (IsCajero) return;
        OpenEditor(null);
    }

    [RelayCommand]
    private void EditProduct()
    {
        if (IsCajero) return;

        if (SelectedProduct is null)
        {
            _dialogs.ShowWarning("Selecciona un producto de la lista para editarlo.");
            return;
        }

        OpenEditor(SelectedProduct);
    }

    private async void OpenEditor(Product? product)
    {
        var editor = new Views.ProductEditorWindow(App.ServiceProvider!)
        {
        };

        editor.LoadProduct(product);
        var result = Helpers.WindowHelper.ShowDialog(editor);

        if (result == true)
            await SearchAsync();
    }

    [RelayCommand]
    private async Task DuplicateAsync()
    {
        if (IsCajero) return;

        if (SelectedProduct is null)
        {
            _dialogs.ShowWarning("Selecciona el producto que deseas duplicar.");
            return;
        }

        await _products.DuplicateAsync(SelectedProduct.Id);
        _dialogs.ShowInfo($"Producto duplicado correctamente.", "Inventario");
        await SearchAsync();
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (IsCajero) return;

        if (SelectedProduct is null)
        {
            _dialogs.ShowWarning("Selecciona el producto que deseas eliminar.");
            return;
        }

        if (!CanDeleteProducts)
        {
            _dialogs.ShowError("Solo un administrador puede eliminar productos.", "Permiso denegado");
            return;
        }

        if (!_dialogs.Confirm($"¿Eliminar el producto '{SelectedProduct.Name}'?", "Confirmar eliminación"))
            return;

        var ok = await _products.DeleteAsync(SelectedProduct.Id);
        if (ok)
        {
            _dialogs.ShowInfo("Producto eliminado correctamente.", "Inventario");
            await SearchAsync();
        }
        else
        {
            _dialogs.ShowError("No se pudo eliminar el producto.", "Inventario");
        }
    }

    [RelayCommand]
    private void ClearFilters()
    {
        SearchTerm = string.Empty;
        SelectedCategory = Categories.FirstOrDefault();
        OnlyActive = false;
        ShowOnlyLowStock = false;
        SearchCommand.Execute(null);
    }

    // ==================== Gestión de categorías ====================

    [RelayCommand]
    private async Task NewCategoryAsync()
    {
        if (IsCajero) return;

        var editor = new Views.CategoryEditorWindow(App.ServiceProvider!);
        editor.LoadCategory(null);

        if (Helpers.WindowHelper.ShowDialog(editor) == true)
        {
            await LoadCategoriesAsync();
            await SearchAsync();
        }
    }

    [RelayCommand]
    private async Task EditCategoryAsync()
    {
        if (IsCajero) return;

        if (SelectedCategory is null || SelectedCategory.Id <= 0)
        {
            _dialogs.ShowWarning("Selecciona una categoría de la lista (no '(Todas)') para editarla.", "Categorías");
            return;
        }

        var editor = new Views.CategoryEditorWindow(App.ServiceProvider!);
        editor.LoadCategory(SelectedCategory);

        if (Helpers.WindowHelper.ShowDialog(editor) == true)
        {
            await LoadCategoriesAsync();
            await SearchAsync();
        }
    }

    [RelayCommand]
    private async Task DeleteCategoryAsync()
    {
        if (IsCajero) return;

        if (SelectedCategory is null || SelectedCategory.Id <= 0)
        {
            _dialogs.ShowWarning("Selecciona una categoría de la lista (no '(Todas)') para eliminarla.", "Categorías");
            return;
        }

        if (!_dialogs.Confirm(
                $"¿Eliminar la categoría '{SelectedCategory.Name}'?\n" +
                "Los productos que la usan quedarán sin categoría.", "Eliminar categoría"))
            return;

        await _products.DeleteCategoryAsync(SelectedCategory.Id);
        await LoadCategoriesAsync();
        await SearchAsync();
    }

    // ==================== Importar / Exportar ====================

    [RelayCommand]
    private void ExportExcel()
    {
        if (IsCajero) return;

        var file = _dialogs.SaveFileDialog(
            "Archivo Excel (*.xlsx)|*.xlsx", "Inventario.xlsx", "Exportar inventario");

        if (file is null) return;

        _excel.ExportProducts(file, Products.ToList());
        _dialogs.ShowInfo($"Inventario exportado a:\n{file}", "Exportar");
    }

    [RelayCommand]
    private async Task ImportExcelAsync()
    {
        if (IsCajero) return;
        var file = _dialogs.OpenFileDialog(
            "Archivo Excel (*.xlsx)|*.xlsx", "Importar productos desde Excel");

        if (file is null) return;

        var result = _excel.ImportProducts(file);

        if (!_dialogs.Confirm(
                $"Se importarán {result.Imported} productos ({result.Skipped} filas omitidas).\n¿Continuar?",
                "Confirmar importación"))
            return;

        var categories = await _products.GetCategoriesAsync();

        foreach (var parsed in result.Products)
        {
            // Buscar o crear la categoría
            Category? category = null;
            if (!string.IsNullOrWhiteSpace(parsed.CategoryName))
            {
                category = categories.FirstOrDefault(c =>
                    c.Name.Equals(parsed.CategoryName, StringComparison.OrdinalIgnoreCase));

                if (category is null)
                {
                    category = await _products.SaveCategoryAsync(new Category { Name = parsed.CategoryName });
                    categories = await _products.GetCategoriesAsync();
                }
            }

            await _products.CreateAsync(new Product
            {
                Code = parsed.Code,
                Barcode = string.IsNullOrWhiteSpace(parsed.Barcode) ? null : parsed.Barcode,
                Name = parsed.Name,
                CategoryId = category?.Id,
                Brand = parsed.Brand,
                PurchasePrice = parsed.PurchasePrice,
                SalePrice = parsed.SalePrice,
                Stock = parsed.Stock,
                MinStock = parsed.MinStock,
                TaxRate = parsed.TaxRate,
                IsActive = parsed.IsActive
            });
        }

        _log.Info("Inventario", $"Importados {result.Imported} productos desde Excel ({file}).");

        var message = $"Importación finalizada. {result.Imported} productos creados.";
        if (result.Errors.Count > 0)
            message += $"\n\nErrores:\n{string.Join("\n", result.Errors.Take(10))}";

        _dialogs.ShowInfo(message, "Importar productos");
        await SearchAsync();
    }

    [RelayCommand]
    private void ExportPdf()
    {
        if (IsCajero) return;

        var file = _dialogs.SaveFileDialog(
            "Archivo PDF (*.pdf)|*.pdf", "Inventario.pdf", "Exportar inventario a PDF");

        if (file is null) return;

        var rows = Products.Select(p => new object?[]
        {
            p.Code, p.Barcode ?? "-", p.Name, p.CategoryName, p.Brand,
            FormatHelper.Currency(p.SalePrice),
            p.Stock, p.MinStock, p.StatusName
        });

        _pdf.GenerateTableReport(
            file, "Reporte de Inventario", $"Generado el {DateTime.Now:dd-MM-yyyy}",
            new[] { "Código", "Barras", "Nombre", "Categoría", "Marca", "P. Venta", "Stock", "Mín.", "Estado" },
            rows);

        _dialogs.ShowInfo($"Inventario exportado a PDF:\n{file}", "Exportar");
    }
}