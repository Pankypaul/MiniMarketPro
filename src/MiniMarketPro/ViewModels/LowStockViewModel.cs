using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Services;
using MiniMarketPro.Models;

namespace MiniMarketPro.ViewModels;

public partial class LowStockViewModel : ObservableObject
{
    public ObservableCollection<Product> LowStockProducts { get; set; } = new();

    private readonly IProductService _products;

    public LowStockViewModel(
        IProductService products)
    {
        _products = products;

        // Cargar datos al instante
        _ = Task.Run(async () => await LoadLowStockAsync());
    }

    private async Task LoadLowStockAsync()
    {
        try
        {
            var items = await _products.GetLowStockAsync();
            LowStockProducts = new ObservableCollection<Product>(items);
        }
        catch { }
    }
}