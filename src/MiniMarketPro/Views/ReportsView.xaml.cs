using System.Windows.Controls;
using MiniMarketPro.ViewModels;

namespace MiniMarketPro.Views;

/// <summary>
/// Vista de reportes.
/// </summary>
public partial class ReportsView : UserControl
{
    public ReportsView() => InitializeComponent();

    private void UserControl_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is ReportsViewModel vm && vm.LoadedCommand.CanExecute(null))
            vm.LoadedCommand.Execute(null);
    }
}