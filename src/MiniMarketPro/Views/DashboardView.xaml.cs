using System.Windows;
using System.Windows.Controls;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.ViewModels;

namespace MiniMarketPro.Views;

/// <summary>
/// Vista del dashboard (código de acompañamiento mínimo; lógica en DashboardViewModel).
/// </summary>
public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
    }

    private void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is DashboardViewModel vm && vm.LoadedCommand.CanExecute(null))
            vm.LoadedCommand.Execute(null);
    }
}