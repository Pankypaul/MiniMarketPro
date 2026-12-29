using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MiniMarketPro.ViewModels;

namespace MiniMarketPro.Views;

/// <summary>
/// Vista del punto de venta (código de acompañamiento mínimo; lógica en SalesViewModel).
/// Incluye captura global de la pistola lectora de códigos de barras.
/// </summary>
public partial class SalesView : UserControl
{
    // Las pistolas lectoras funcionan como teclados: escriben el código y pulsan Enter.
    // Este buffer permite escanear con el foco en CUALQUIER parte de la pantalla de ventas.
    private string _scanBuffer = string.Empty;

    public SalesView()
    {
        InitializeComponent();
    }

    private void UserControl_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is SalesViewModel vm && vm.LoadedCommand.CanExecute(null))
            vm.LoadedCommand.Execute(null);

        // Foco inicial en el campo de código (listo para escanear o escribir a mano)
        BarcodeTextBox?.Focus();
    }

    /// <summary>
    /// Captura dígitos escritos por la pistola lectora y agrega el producto al carrito
    /// cuando llega el Enter final, sin importar dónde esté el foco.
    /// No interfiere cuando el usuario está escribiendo en un campo de texto.
    /// </summary>
    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not SalesViewModel vm) return;

        // No interferir con la escritura normal en campos de texto
        if (e.OriginalSource is System.Windows.Controls.TextBox)
            return;

        // Dígitos del teclado numérico o principal → acumular
        if (e.Key is >= Key.D0 and <= Key.D9)
        {
            _scanBuffer += (char)('0' + (e.Key - Key.D0));
            e.Handled = true;
            return;
        }

        if (e.Key is >= Key.NumPad0 and <= Key.NumPad9)
        {
            _scanBuffer += (char)('0' + (e.Key - Key.NumPad0));
            e.Handled = true;
            return;
        }

        // Enter: fin del código escaneado → agregar al carrito
        if (e.Key == Key.Enter && _scanBuffer.Length > 0)
        {
            var code = _scanBuffer;
            _scanBuffer = string.Empty;

            vm.ScanBarcodeCommand.Execute(code);
            e.Handled = true;
        }
    }

    /// <summary>Doble clic sobre un producto del listado: lo agrega al carrito.</summary>
    private void OnProductsMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is SalesViewModel vm && vm.AddSelectedProductCommand.CanExecute(null))
            vm.AddSelectedProductCommand.Execute(null);
    }

    /// <summary>
    /// Formatea el "Monto recibido" con puntos de mil mientras se escribe (ej. 10.000).
    /// </summary>
    private void OnAmountPaidTextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is System.Windows.Controls.TextBox textBox)
            MiniMarketPro.Helpers.ThousandsFormatter.Apply(textBox);
    }

    /// <summary>
    /// Al terminar de editar una celda del carrito (ej. la cantidad) se recalculan los totales.
    /// Valida que la cantidad sea un entero dentro del stock disponible.
    /// </summary>
    private void OnCartCellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        if (DataContext is not SalesViewModel vm) return;

        if (e.Column.Header?.ToString() == "Cantidad"
            && e.Row.Item is MiniMarketPro.Services.CartItem item
            && e.EditingElement is TextBox tb)
        {
            var text = tb.Text.Trim();
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (int.TryParse(text, out var qty))
                {
                    if (qty < 1) qty = 1;
                    if (qty > item.AvailableStock)
                    {
                        MessageBox.Show(
                            $"Solo hay {item.AvailableStock} unidades disponibles de '{item.Description}'.",
                            "Stock insuficiente",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        qty = item.AvailableStock;
                    }
                    item.Quantity = qty;
                }
                else
                {
                    if (item.Quantity < 1) item.Quantity = 1;
                }

                vm.RecalculateTotals();
            }));
            return;
        }

        Dispatcher.BeginInvoke(new Action(() => vm.RecalculateTotals()));
    }

    /// <summary>Confirma la cantidad escrita al salir del cuadro.</summary>
    private void OnQuantityLostFocus(object sender, RoutedEventArgs e)
    {
        CommitQuantityTextBox(sender);
    }

    /// <summary>Confirma la cantidad escrita al presionar Enter.</summary>
    private void OnQuantityKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            CommitQuantityTextBox(sender);
            e.Handled = true;
            Keyboard.ClearFocus();
        }
    }

    /// <summary>Selecciona todo el texto al enfocar para poder escribir la cantidad de inmediato.</summary>
    private void OnQuantityGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is TextBox tb)
            tb.SelectAll();
    }

    /// <summary>Selecciona todo el texto al hacer doble clic.</summary>
    private void OnQuantityMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is TextBox tb)
            tb.SelectAll();
    }

    /// <summary>
    /// Lee la cantidad escrita en el TextBox del carrito, la valida contra stock y actualiza el total.
    /// </summary>
    private void CommitQuantityTextBox(object sender)
    {
        if (DataContext is not SalesViewModel vm) return;
        if (sender is not TextBox tb) return;
        if (tb.DataContext is not MiniMarketPro.Services.CartItem item) return;

        var text = tb.Text.Trim();
        if (int.TryParse(text, out var qty))
        {
            if (qty < 1) qty = 1;
            if (qty > item.AvailableStock)
            {
                MessageBox.Show(
                    $"Solo hay {item.AvailableStock} unidades disponibles de '{item.Description}'.",
                    "Stock insuficiente",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                qty = item.AvailableStock;
            }

            item.Quantity = qty;
        }
        else
        {
            if (item.Quantity < 1) item.Quantity = 1;
        }

        // Refrescar desde el binding sin romperlo (no usar tb.Text = ..., eso mata el binding)
        tb.GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();
        vm.RecalculateTotals();
    }
}