using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Services;
using MiniMarketPro.ViewModels.Base;

namespace MiniMarketPro.ViewModels;

/// <summary>
/// ViewModel de la sección Caja: apertura, cierre, ingresos, retiros y saldos.
/// </summary>
public partial class CashViewModel : ObservableObject, INavigableViewModel
{
    private readonly ICashRegisterService _cash;
    private readonly IDialogService _dialogs;
    private readonly ISettingsService _settings;
    private readonly ILogService _log;

    public CashViewModel(
        ICashRegisterService cash,
        IDialogService dialogs,
        ISettingsService settings,
        ILogService log)
    {
        _cash = cash;
        _dialogs = dialogs;
        _settings = settings;
        _log = log;
    }

    // ==================== Estado ====================
    [ObservableProperty] private bool _isCashOpen;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private string _openedAtText = "—";
    [ObservableProperty] private string _openedByText = "—";

    // ==================== Saldos ====================
    [ObservableProperty] private decimal _openingAmount;
    [ObservableProperty] private decimal _cashSales;
    [ObservableProperty] private decimal _cardSales;
    [ObservableProperty] private decimal _transferSales;
    [ObservableProperty] private decimal _incomes;
    [ObservableProperty] private decimal _withdrawals;
    [ObservableProperty] private decimal _expectedAmount;
    [ObservableProperty] private decimal _countedAmount;
    [ObservableProperty] private decimal _difference;

    // ==================== Movimientos ====================
    public ObservableCollection<CashMovement> Movements { get; } = new();

    // ==================== Formulario de apertura ====================
    [ObservableProperty] private string _openingAmountText = "0";
    [ObservableProperty] private string _operationAmountText = "0";
    [ObservableProperty] private string _operationReason = string.Empty;

    public bool CanManageCash => true; // Administrador y cajero pueden operar caja

    [RelayCommand]
    private async Task LoadedAsync() => await RefreshAsync();

    public void OnNavigatedTo() => LoadedCommand.Execute(null);

    [RelayCommand]
    private async Task RefreshAsync()
    {
        var register = await _cash.GetCurrentAsync();

        if (register is null)
        {
            IsCashOpen = false;
            StatusMessage = "Caja cerrada";
            OpeningAmount = 0; CashSales = 0; Incomes = 0; Withdrawals = 0;
            ExpectedAmount = 0; CountedAmount = 0; Difference = 0;
            Movements.Clear();
            return;
        }

        var summary = await _cash.GetSessionSummaryAsync(register);

        IsCashOpen = true;
        StatusMessage = "Caja abierta";
        OpenedAtText = FormatHelper.DateTime(register.OpenedAt);
        OpenedByText = register.OpenedByUser?.FullName ?? "—";

        OpeningAmount = summary.OpeningAmount;
        CashSales = summary.CashSales;
        CardSales = summary.CardSales;
        TransferSales = summary.TransferSales;
        Incomes = summary.Incomes;
        Withdrawals = summary.Withdrawals;
        ExpectedAmount = summary.ExpectedAmount;
        CountedAmount = summary.CountedAmount;
        Difference = summary.Difference;

        Movements.Clear();
        foreach (var m in register.Movements.OrderByDescending(m => m.CreatedAt))
            Movements.Add(m);
    }

    [RelayCommand]
    private async Task OpenCashAsync()
    {
        if (IsCashOpen)
        {
            _dialogs.ShowWarning("Ya existe una caja abierta.", "Abrir caja");
            return;
        }

        if (!FormatHelper.TryParseDecimal(OpeningAmountText, out var amount) || amount < 0)
        {
            _dialogs.ShowWarning("Ingresa un monto inicial válido (por ejemplo 5000).", "Abrir caja");
            return;
        }

        var register = await _cash.OpenAsync(amount, "Apertura desde el sistema");
        _dialogs.ShowInfo($"Caja abierta con saldo inicial {FormatHelper.Currency(amount)}.", "Abrir caja");

        await RefreshAsync();
    }

    [RelayCommand]
    private async Task CloseCashAsync()
    {
        if (!IsCashOpen)
        {
            _dialogs.ShowWarning("No hay ninguna caja abierta.", "Cerrar caja");
            return;
        }

        if (!FormatHelper.TryParseDecimal(OperationAmountText, out var counted))
            counted = ExpectedAmount;

        var warning = Difference != 0m
            ? $"\n\nDiferencia detectada: {FormatHelper.Currency(Difference)}"
            : string.Empty;

        if (!_dialogs.Confirm(
                $"Saldo esperado: {FormatHelper.Currency(ExpectedAmount)}\n" +
                $"Monto contado: {FormatHelper.Currency(counted)}{warning}\n\n" +
                "¿Confirmar el cierre de caja?", "Cerrar caja"))
            return;

        var result = await _cash.CloseAsync(counted, "Cierre desde el sistema");

        if (result.Success)
        {
            _dialogs.ShowInfo("Caja cerrada correctamente.", "Cerrar caja");
            await RefreshAsync();
        }
        else
        {
            _dialogs.ShowError(result.Message, "Cerrar caja");
        }
    }

    [RelayCommand]
    private async Task RegisterIncomeAsync()
        => await RegisterMovementAsync(CashMovementType.Income);

    [RelayCommand]
    private async Task RegisterWithdrawalAsync()
        => await RegisterMovementAsync(CashMovementType.Withdrawal);

    private async Task RegisterMovementAsync(CashMovementType type)
    {
        if (!IsCashOpen)
        {
            _dialogs.ShowWarning("Abre la caja antes de registrar movimientos.", "Caja cerrada");
            return;
        }

        if (!FormatHelper.TryParseDecimal(OperationAmountText, out var amount) || amount <= 0)
        {
            _dialogs.ShowWarning("Ingresa un monto válido mayor a cero.", "Movimiento de caja");
            return;
        }

        if (string.IsNullOrWhiteSpace(OperationReason))
        {
            _dialogs.ShowWarning("Describe el motivo del movimiento.", "Movimiento de caja");
            return;
        }

        var ok = type == CashMovementType.Income
            ? await _cash.RegisterIncomeAsync(amount, OperationReason)
            : await _cash.RegisterWithdrawalAsync(amount, OperationReason);

        if (ok)
        {
            _dialogs.ShowInfo(
                $"{(type == CashMovementType.Income ? "Ingreso" : "Retiro")} de {FormatHelper.Currency(amount)} registrado.",
                "Movimiento de caja");

            OperationAmountText = "0";
            OperationReason = string.Empty;
            await RefreshAsync();
        }
        else
        {
            _dialogs.ShowError(
                "No se pudo registrar el movimiento. Verifica que el monto no supere el saldo disponible.",
                "Movimiento de caja");
        }
    }
}