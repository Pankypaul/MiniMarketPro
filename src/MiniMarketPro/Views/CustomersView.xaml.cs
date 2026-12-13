using System.Windows.Controls;
using System.Windows.Input;
using MiniMarketPro.ViewModels;

namespace MiniMarketPro.Views;

/// <summary>
/// Vista de clientes.
/// </summary>
public partial class CustomersView : UserControl
{
    public CustomersView() => InitializeComponent();

    private void UserControl_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is CustomersViewModel vm && vm.LoadedCommand.CanExecute(null))
            vm.LoadedCommand.Execute(null);
    }

    private void OnCustomersDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is CustomersViewModel vm && vm.EditCustomerCommand.CanExecute(null))
            vm.EditCustomerCommand.Execute(null);
    }
}