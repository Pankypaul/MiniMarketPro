namespace MiniMarketPro.Services;

/// <summary>
/// Servicio de navegación entre vistas (MVVM).
/// </summary>
public interface INavigationService
{
    object? CurrentViewModel { get; }
    void NavigateTo<TViewModel>() where TViewModel : notnull;
    void NavigateTo(object viewModel);

    /// <summary>
    /// Navega resolviendo la instancia del ViewModel desde el contenedor de dependencias
    /// a partir de su tipo (usado por el menú lateral).
    /// </summary>
    void NavigateTo(Type viewModelType);

    event EventHandler<object>? Navigated;
}

public class NavigationService : INavigationService
{
    private readonly IServiceProvider _provider;

    public NavigationService(IServiceProvider provider) => _provider = provider;

    public object? CurrentViewModel { get; private set; }

    public event EventHandler<object>? Navigated;

    public void NavigateTo<TViewModel>() where TViewModel : notnull
    {
        var vm = _provider.GetService(typeof(TViewModel))
            ?? throw new InvalidOperationException(
                $"El ViewModel '{typeof(TViewModel).Name}' no está registrado en el contenedor de dependencias.");

        NavigateTo(vm);
    }

    public void NavigateTo(object viewModel)
    {
        CurrentViewModel = viewModel;
        if (viewModel is MiniMarketPro.ViewModels.Base.INavigableViewModel navigable)
        {
            navigable.OnNavigatedTo();
        }

        Navigated?.Invoke(this, viewModel);
    }

    /// <summary>
    /// Resuelve el ViewModel desde DI y navega a él.
    /// </summary>
    public void NavigateTo(Type viewModelType)
    {
        var viewModel = _provider.GetService(viewModelType)
            ?? throw new InvalidOperationException(
                $"El ViewModel '{viewModelType.Name}' no está registrado en el contenedor de dependencias.");

        NavigateTo(viewModel);
    }
}