using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Models;
using MiniMarketPro.Services;
using MiniMarketPro.ViewModels.Base;

namespace MiniMarketPro.ViewModels;

/// <summary>
/// ViewModel para la vista de productos con stock bajo para el rol de cajero.
/// </summary>
public partial class LowStockViewModel : ObservableObject, INavigableViewModel
{
    private readonly IProductService _products;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;

    [ObservableProperty]
    private ObservableCollection<Product> _lowStockProducts = new();

    public LowStockViewModel(
        IProductService products,
        INavigationService navigation,
        IDialogService dialogs)
    {
        _products = products;
        _navigation = navigation;
        _dialogs = dialogs;
    }

    public ICommand RefreshCommand { get; } = new RelayCommand(async () => await LoadLowStockAsync());

    public void OnNavigatedTo()
    {
        _ = LoadLowStockAsync();
    }

    private async Task LoadLowStockAsync()
    {
        try
        {
            var items = await _products.GetLowStockAsync();
            LowStockProducts = new ObservableCollection<Product>(items);
        }
        catch (Exception ex)
        {
            // Log error if needed
        }
    }
}