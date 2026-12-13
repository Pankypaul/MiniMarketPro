using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using MiniMarketPro.Models;
using MiniMarketPro.Services;

namespace MiniMarketPro.Views;

/// <summary>
/// Editor de categorías de productos (crear / editar / eliminar).
/// </summary>
public partial class CategoryEditorWindow : Window
{
    private readonly IProductService _products;
    private Category _category = new();
    private bool _isNew = true;

    public CategoryEditorWindow(IServiceProvider provider)
    {
        InitializeComponent();
        _products = provider.GetRequiredService<IProductService>();
    }

    public void LoadCategory(Category? category)
    {
        _isNew = category is null;
        _category = category ?? new Category { IsActive = true };
        Title = _isNew ? "Nueva categoría" : "Editar categoría";

        NameBox.Text = _category.Name;
        DescriptionBox.Text = _category.Description;
        ActiveCheck.IsChecked = _category.IsActive;

        if (!_isNew)
            DeleteButton.Visibility = Visibility.Visible;
    }

    private async void OnSaveClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text.Trim()))
        {
            ShowError("El nombre de la categoría es obligatorio.");
            return;
        }

        _category.Name = NameBox.Text.Trim();
        _category.Description = DescriptionBox.Text.Trim();
        _category.IsActive = ActiveCheck.IsChecked == true;

        await _products.SaveCategoryAsync(_category);

        DialogResult = true;
        Close();
    }

    private async void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        if (_isNew) return;

        if (MessageBox.Show($"¿Eliminar la categoría '{_category.Name}'?\n" +
                "Los productos quedarán sin categoría.", "Confirmar eliminación",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        await _products.DeleteCategoryAsync(_category.Id);
        DialogResult = true;
        Close();
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}