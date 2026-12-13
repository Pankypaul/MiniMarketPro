using System.Windows.Controls;
using System.Windows.Input;
using MiniMarketPro.ViewModels;

namespace MiniMarketPro.Views;

/// <summary>
/// Vista de usuarios.
/// </summary>
public partial class UsersView : UserControl
{
    public UsersView() => InitializeComponent();

    private void UserControl_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is UsersViewModel vm && vm.LoadedCommand.CanExecute(null))
            vm.LoadedCommand.Execute(null);
    }

    private void OnUsersDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is UsersViewModel vm && vm.EditUserCommand.CanExecute(null))
            vm.EditUserCommand.Execute(null);
    }
}