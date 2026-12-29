using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Repositories;

namespace MiniMarketPro.Services;

/// <summary>
/// Servicio de caja: apertura, cierre, ingresos, retiros y cálculo de saldos.
/// </summary>
public interface ICashRegisterService
{
    Task<CashRegister?> GetCurrentAsync(CancellationToken ct = default);
    Task<bool> IsOpenAsync(CancellationToken ct = default);
    Task<CashRegister> OpenAsync(decimal openingAmount, string notes, CancellationToken ct = default);
    Task<CashCloseResult> CloseAsync(decimal countedAmount, string notes, CancellationToken ct = default);
    Task<bool> RegisterIncomeAsync(decimal amount, string reason, CancellationToken ct = default);
    Task<bool> RegisterWithdrawalAsync(decimal amount, string reason, CancellationToken ct = default);
    Task<CashSummary> GetSessionSummaryAsync(CashRegister register, CancellationToken ct = default);
    Task<IReadOnlyList<CashRegister>> GetHistoryAsync(DateTime? from, DateTime? to, CancellationToken ct = default);
}

/// <summary>Resumen de la sesión de caja actual.</summary>
public class CashSummary
{
    public decimal OpeningAmount { get; set; }
    public decimal CashSales { get; set; }
    public decimal CardSales { get; set; }
    public decimal TransferSales { get; set; }
    public decimal Incomes { get; set; }
    public decimal Withdrawals { get; set; }
    public decimal ExpectedAmount { get; set; }
    public decimal CountedAmount { get; set; }
    public decimal Difference { get; set; }
}

/// <summary>Resultado del cierre de caja.</summary>
public class CashCloseResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public CashSummary? Summary { get; set; }
}

public class CashRegisterService : ICashRegisterService
{
    private readonly ICashRegisterRepository _cash;
    private readonly ISaleRepository _sales;
    private readonly ILogService _log;

    public CashRegisterService(ICashRegisterRepository cash, ISaleRepository sales, ILogService log)
    {
        _cash = cash;
        _sales = sales;
        _log = log;
    }

    public async Task<CashRegister?> GetCurrentAsync(CancellationToken ct = default)
        => await _cash.GetOpenAsync(ct);

    public async Task<bool> IsOpenAsync(CancellationToken ct = default)
        => await _cash.GetOpenAsync(ct) is not null;

    public async Task<CashRegister> OpenAsync(decimal openingAmount, string notes, CancellationToken ct = default)
    {
        var existing = await _cash.GetOpenAsync(ct);
        if (existing is not null)
            throw new InvalidOperationException("Ya existe una caja abierta. Debe cerrarla antes de abrir una nueva.");

        var register = new CashRegister
        {
            OpenedAt = DateTime.Now,
            OpenedByUserId = SessionContext.Instance.CurrentUser?.Id,
            OpeningAmount = openingAmount,
            Status = CashRegisterStatus.Open,
            Notes = notes ?? string.Empty
        };

        await _cash.AddAsync(register, ct);
        _log.Info("Caja", $"Caja abierta con saldo inicial ${openingAmount:N0}.");
        return register;
    }

    public async Task<CashCloseResult> CloseAsync(decimal countedAmount, string notes, CancellationToken ct = default)
    {
        var register = await _cash.GetOpenAsync(ct);
        if (register is null)
            return new CashCloseResult { Success = false, Message = "No hay ninguna caja abierta." };

        var summary = await GetSessionSummaryAsync(register, ct);

        register.ClosedAt = DateTime.Now;
        register.ClosedByUserId = SessionContext.Instance.CurrentUser?.Id;
        register.ClosingAmount = countedAmount;
        register.Status = CashRegisterStatus.Closed;
        register.Notes = notes ?? register.Notes;

        _cash.Update(register);
        await _cash.SaveChangesAsync(ct);

        _log.Info("Caja",
            $"Caja cerrada. Esperado: ${summary.ExpectedAmount:N0} / Contado: ${countedAmount:N0} / Diferencia: ${summary.Difference:N0}.");

        return new CashCloseResult { Success = true, Message = "Caja cerrada correctamente.", Summary = summary };
    }

    public async Task<bool> RegisterIncomeAsync(decimal amount, string reason, CancellationToken ct = default)
        => await RegisterMovementAsync(CashMovementType.Income, amount, reason, ct);

    public async Task<bool> RegisterWithdrawalAsync(decimal amount, string reason, CancellationToken ct = default)
        => await RegisterMovementAsync(CashMovementType.Withdrawal, amount, reason, ct);

    private async Task<bool> RegisterMovementAsync(
        CashMovementType type, decimal amount, string reason, CancellationToken ct)
    {
        if (amount <= 0) return false;

        var register = await _cash.GetOpenAsync(ct);
        if (register is null) return false;

        // Validar que un retiro no deje el saldo negativo
        if (type == CashMovementType.Withdrawal)
        {
            var summary = await GetSessionSummaryAsync(register, ct);
            if (amount > summary.ExpectedAmount) return false;
        }

        await _cash.AddMovementAsync(new CashMovement
        {
            CashRegisterId = register.Id,
            Type = type,
            Amount = amount,
            Reason = reason ?? string.Empty,
            UserId = SessionContext.Instance.CurrentUser?.Id,
            CreatedAt = DateTime.Now
        }, ct);

        _log.Info("Caja",
            $"{(type == CashMovementType.Income ? "Ingreso" : "Retiro")} de ${amount:N0} registrado. Motivo: {reason}");

        return true;
    }

    /// <summary>
    /// Calcula el resumen de la sesión: ventas en efectivo, tarjeta, transferencia, ingresos, retiros y saldo esperado.
    /// </summary>
    public async Task<CashSummary> GetSessionSummaryAsync(CashRegister register, CancellationToken ct = default)
    {
        var from = register.OpenedAt;
        var to = register.ClosedAt ?? DateTime.Now.AddSeconds(1);

        // Traemos todas las ventas del periodo (sin filtrar por método de pago)
        var allSales = await _sales.SearchAsync(from, to, null, null, SaleStatus.Completed, null, ct);

        var cashSales = allSales.Where(s => s.PaymentMethod == PaymentMethod.Cash).Sum(s => s.Total);
        var cardSales = allSales.Where(s => s.PaymentMethod == PaymentMethod.Card).Sum(s => s.Total);
        var transferSales = allSales.Where(s => s.PaymentMethod == PaymentMethod.Transfer).Sum(s => s.Total);

        var incomes = register.Movements
            .Where(m => m.Type == CashMovementType.Income)
            .Sum(m => m.Amount);

        var withdrawals = register.Movements
            .Where(m => m.Type == CashMovementType.Withdrawal)
            .Sum(m => m.Amount);

        var expected = register.OpeningAmount + cashSales + cardSales + transferSales + incomes - withdrawals;

        return new CashSummary
        {
            OpeningAmount = register.OpeningAmount,
            CashSales = cashSales,
            CardSales = cardSales,
            TransferSales = transferSales,
            Incomes = incomes,
            Withdrawals = withdrawals,
            ExpectedAmount = expected,
            CountedAmount = register.ClosingAmount ?? expected,
            Difference = (register.ClosingAmount ?? expected) - expected
        };
    }

    public async Task<IReadOnlyList<CashRegister>> GetHistoryAsync(
        DateTime? from, DateTime? to, CancellationToken ct = default)
        => await _cash.GetHistoryAsync(from, to, ct);
}