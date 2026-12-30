using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MiniMarketPro.ViewModels;

namespace MiniMarketPro.Views;

/// <summary>
/// Vista de inventario.
/// </summary>
public partial class ProductsView : UserControl
{
    public ProductsView() => InitializeComponent();

    private void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is ProductsViewModel vm && vm.LoadedCommand.CanExecute(null))
            vm.LoadedCommand.Execute(null);
    }

    /// <summary>Abre o cierra el menú de filtros rápidos.</summary>
    private void OnFiltersClick(object sender, RoutedEventArgs e)
        => FiltersPopup.IsOpen = !FiltersPopup.IsOpen;

    /// <summary>Doble clic sobre un producto: abre el editor (solo Admin).</summary>
    private void OnProductsDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is ProductsViewModel vm && !vm.IsCajero && vm.EditProductCommand.CanExecute(null))
            vm.EditProductCommand.Execute(null);
    }
}