using CommunityToolkit.Mvvm.ComponentModel;

namespace MiniMarketPro.ViewModels;

/// <summary>
/// ViewModel para la vista de productos con stock bajo.
/// </summary>
public partial class LowStockViewModel : ObservableObject
{
    public LowStockViewModel()
    {
        // Se podría filtrar aquí usando el repositorio de productos,
        // por ahora dejamos datos de diseño.
    }
}