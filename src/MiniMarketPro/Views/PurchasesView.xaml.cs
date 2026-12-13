using System.Windows.Controls;
using System.Windows.Input;
using MiniMarketPro.ViewModels;

namespace MiniMarketPro.Views;

/// <summary>
/// Vista de compras.
/// </summary>
public partial class PurchasesView : UserControl
{
    public PurchasesView() => InitializeComponent();

    private void UserControl_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is PurchasesViewModel vm && vm.LoadedCommand.CanExecute(null))
            vm.LoadedCommand.Execute(null);
    }

    private void OnPurchasesDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is PurchasesViewModel vm && vm.ViewDetailCommand.CanExecute(null))
            vm.ViewDetailCommand.Execute(null);
    }
}