using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Repositories;
using MiniMarketPro.Services;

namespace MiniMarketPro.Views;

/// <summary>
/// Editor de productos (crear / editar). La lógica de persistencia vive en
/// ProductService; aquí solo se mapea el formulario con la entidad.
/// </summary>
public partial class ProductEditorWindow : Window
{
    private readonly IServiceProvider _provider;
    private readonly IProductService _products;
    private readonly IProductRepository _productRepository;

    private Product _product = new();
    private bool _isNew = true;

    public ProductEditorWindow(IServiceProvider provider)
    {
        InitializeComponent();

        _provider = provider;
        _products = provider.GetRequiredService<IProductService>();
        _productRepository = provider.GetRequiredService<IProductRepository>();

        Loaded += OnLoaded;
    }

    /// <summary>
    /// Prepara el editor para un producto existente (o uno nuevo si es null).
    /// </summary>
    public void LoadProduct(Product? product)
    {
        _isNew = product is null;
        _product = product ?? new Product { IsActive = true, TaxRate = 19m };

        Title = _isNew ? "Nuevo producto" : "Editar producto";

        CodeBox.Text = _product.Code;
        BarcodeBox.Text = _product.Barcode ?? string.Empty;
        NameBox.Text = _product.Name;
        CategoryCombo.SelectedValue = _product.CategoryId ?? 0;
        BrandBox.Text = _product.Brand;

        // Los precios arrancan vacíos si son 0 (sin el "0" molesto) y con puntos de mil si tienen valor.
        PurchasePriceBox.Text = Formatear(_product.PurchasePrice);
        SalePriceBox.Text = Formatear(_product.SalePrice);

        StockBox.Text = _product.Stock.ToString();
        MinStockBox.Text = _product.MinStock.ToString();
        TaxBox.Text = _product.TaxRate.ToString("0");
        ImageBox.Text = _product.ImagePath ?? string.Empty;
        ActiveCheck.IsChecked = _product.IsActive;

        if (!_isNew)
            DeleteButton.Visibility = Visibility.Visible;
    }

    /// <summary>Formatea un monto con puntos de mil; si es cero lo deja vacío.</summary>
    private static string Formatear(decimal valor)
        => valor > 0m ? valor.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("es-CL")) : string.Empty;

    /// <summary>
    /// Aplica puntos de mil automáticos a los campos de precio mientras se escribe,
    /// igual que el "Monto recibido" del punto de venta.
    /// </summary>
    private void OnPriceTextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is TextBox textBox)
            Helpers.ThousandsFormatter.Apply(textBox);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Flujo típico en el local: escanear primero el producto nuevo.
        if (_isNew) BarcodeBox.Focus(); else CodeBox.Focus();

        var categories = await _products.GetCategoriesAsync();

        CategoryCombo.ItemsSource = categories;
        CategoryCombo.SelectedValue = _product.CategoryId ?? 0;
    }

    private void OnSelectImageClick(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Imágenes (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg",
            Title = "Seleccionar imagen del producto"
        };

        if (dialog.ShowDialog(this) == true)
            ImageBox.Text = dialog.FileName;
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e)
    {
        var code = CodeBox.Text.Trim();
        var name = NameBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
        {
            ShowError("El código y el nombre son obligatorios.");
            return;
        }

        if (await _productRepository.CodeExistsAsync(code, _isNew ? null : _product.Id))
        {
            ShowError($"Ya existe un producto con el código '{code}'.");
            return;
        }

        var barcode = BarcodeBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(barcode) &&
            await _productRepository.BarcodeExistsAsync(barcode, _isNew ? null : _product.Id))
        {
            ShowError($"Ya existe un producto con el código de barras '{barcode}'.");
            return;
        }

        if (!FormatHelper.TryParseDecimal(PurchasePriceBox.Text, out var purchasePrice) ||
            !FormatHelper.TryParseDecimal(SalePriceBox.Text, out var salePrice) ||
            !FormatHelper.TryParseInt(StockBox.Text, out var stock) ||
            !FormatHelper.TryParseInt(MinStockBox.Text, out var minStock) ||
            !FormatHelper.TryParseDecimal(TaxBox.Text, out var tax))
        {
            ShowError("Revisa los valores numéricos (precios, stock, mínimo e IVA).");
            return;
        }

        _product.Code = code;
        _product.Barcode = string.IsNullOrWhiteSpace(barcode) ? null : barcode;
        _product.Name = name;
        _product.CategoryId = CategoryCombo.SelectedValue is int categoryId && categoryId > 0 ? categoryId : null;
        _product.Brand = BrandBox.Text.Trim();
        _product.PurchasePrice = purchasePrice;
        _product.SalePrice = salePrice;
        _product.Stock = stock;
        _product.MinStock = minStock;
        _product.TaxRate = tax is >= 0 and <= 100 ? tax : 19m;
        _product.ImagePath = string.IsNullOrWhiteSpace(ImageBox.Text) ? null : ImageBox.Text.Trim();
        _product.IsActive = ActiveCheck.IsChecked == true;

        if (_isNew)
            await _products.CreateAsync(_product);
        else
            await _products.UpdateAsync(_product);

        DialogResult = true;
        Close();
    }

    private async void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        if (_isNew) return;

        if (MessageBox.Show($"¿Eliminar el producto '{_product.Name}'?", "Confirmar eliminación",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        await _products.DeleteAsync(_product.Id);
        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}