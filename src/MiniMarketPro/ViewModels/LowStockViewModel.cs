using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Services;
using MiniMarketPro.ViewModels.Base;

namespace MiniMarketPro.ViewModels;

/// <summary>
/// ViewModel para la vista de Stock Bajo.
/// Muestra un resumen de productos con stock bajo (≤5 o = 0).
/// </summary>
public partial class LowStockViewModel : ObservableObject, INavigableViewModel
{
    [ObservableProperty] private int _totalLowStock;
    [ObservableProperty] private decimal _totalValueLowStock;

    /// <summary>
    /// Indica si hay productos con stock bajo para controlar la visibilidad del mensaje.
    /// </summary>
    [ObservableProperty] private bool _hasLowStockProducts = true;

    private readonly IProductService _products;

    public LowStockViewModel(IProductService products)
    {
        _products = products;
    }

    /// <summary>
    /// Carga los datos de stock bajo al navegar a esta vista.
    /// Se ejecuta automáticamente cuando el NavigationService llama a OnNavigatedTo().
    /// </summary>
    public void OnNavigatedTo()
    {
        _ = LoadLowStockAsync();
    }

    private async Task LoadLowStockAsync()
    {
        try
        {
            var items = await _products.GetLowStockAsync();
            TotalLowStock = items.Count;
            TotalValueLowStock = items.Sum(p => p.SalePrice * p.Stock);
            HasLowStockProducts = items.Count > 0;
        }
        catch
        {
            // Error capturado - no romper la navegación
            TotalLowStock = 0;
            TotalValueLowStock = 0m;
            HasLowStockProducts = false;
        }
    }
}