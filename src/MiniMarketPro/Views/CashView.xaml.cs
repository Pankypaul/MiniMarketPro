using System.Windows.Controls;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Helpers;
using MiniMarketPro.ViewModels;

namespace MiniMarketPro.Views;

/// <summary>
/// Vista de caja.
/// </summary>
public partial class CashView : UserControl
{
    public CashView() => InitializeComponent();

    private void UserControl_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is CashViewModel vm && vm.LoadedCommand.CanExecute(null))
            vm.LoadedCommand.Execute(null);
    }

    /// <summary>
    /// Formatea el monto con separador de miles mientras se escribe (ej. 10.000).
    /// </summary>
    private void OnAmountTextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is TextBox textBox)
            ThousandsFormatter.Apply(textBox);
    }
}