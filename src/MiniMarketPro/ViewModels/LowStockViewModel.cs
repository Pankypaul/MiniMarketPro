using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Models;
using MiniMarketPro.Services;
using MiniMarketPro.ViewModels.Base;

namespace MiniMarketPro.ViewModels;

public partial class LowStockViewModel : ObservableObject, INavigableViewModel
{
    private ObservableCollection<Product> _lowStockProducts = new();

    public ObservableCollection<Product> LowStockProducts
    {
        get => _lowStockProducts;
        set
        {
            _lowStockProducts = value;
            OnPropertyChanged();
        }
    }

    public ICommand RefreshCommand { get; } = new RelayCommand(async () => await LoadLowStockAsync());

    private readonly IProductService _products;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;

    public LowStockViewModel(
        IProductService products,
        INavigationService navigation,
        IDialogService dialogs)
    {
        _products = products;
        _navigation = navigation;
        _dialogs = dialogs;

        // Cargar datos al crear el ViewModel
        _ = Task.Run(async () => await LoadLowStockAsync());
    }

    public void OnNavigatedTo()
    {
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