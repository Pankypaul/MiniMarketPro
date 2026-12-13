using System.Windows.Controls;
using System.Windows.Input;
using MiniMarketPro.ViewModels;

namespace MiniMarketPro.Views;

/// <summary>
/// Vista del historial de ventas.
/// </summary>
public partial class HistoryView : UserControl
{
    public HistoryView() => InitializeComponent();

    private void UserControl_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is HistoryViewModel vm && vm.LoadedCommand.CanExecute(null))
            vm.LoadedCommand.Execute(null);
    }

    /// <summary>Doble clic sobre una venta: abre su detalle.</summary>
    private void OnSalesDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is HistoryViewModel vm && vm.ViewDetailCommand.CanExecute(null))
            vm.ViewDetailCommand.Execute(null);
    }
}