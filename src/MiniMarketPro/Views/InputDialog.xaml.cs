using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MiniMarketPro.Views;

/// <summary>
/// Diálogo de entrada de texto reutilizable (cantidades, montos, motivos, etc.).
/// </summary>
public partial class InputDialog : Window
{
    /// <summary>Valor ingresado por el usuario.</summary>
    public string Value => ValueBox.Text.Trim();

    private readonly bool _numeric;
    private readonly int _maxDecimals;

    public InputDialog(string title, string prompt, string initialValue = "",
        bool numeric = false, int maxDecimals = 2)
    {
        InitializeComponent();

        TitleText.Text = title;
        Title = title;
        PromptText.Text = prompt;
        ValueBox.Text = initialValue;

        _numeric = numeric;
        _maxDecimals = maxDecimals;

        Loaded += (_, _) =>
        {
            ValueBox.Focus();
            ValueBox.SelectAll();
        };
    }

    private void OnAccept(object sender, RoutedEventArgs e)
    {
        if (_numeric && !decimal.TryParse(Value, out var number))
        {
            MessageBox.Show("Ingresa un valor numérico válido.", "Valor inválido",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
        Close();
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            OnAccept(sender, e);
        }
    }
}