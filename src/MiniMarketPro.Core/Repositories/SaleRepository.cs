using Microsoft.EntityFrameworkCore;
using MiniMarketPro.Data;
using MiniMarketPro.Models;

namespace MiniMarketPro.Repositories;

/// <summary>
/// Repositorio de ventas con consultas específicas del historial y reportes.
/// </summary>
public interface ISaleRepository : IRepository<Sale>
{
    Task<Sale?> GetWithItemsAsync(int id, CancellationToken ct = default);
    Task<Sale?> GetByNumberAsync(string number, CancellationToken ct = default);
    Task<IReadOnlyList<Sale>> SearchAsync(
        DateTime? from, DateTime? to, int? userId, PaymentMethod? paymentMethod,
        SaleStatus? status, string? term, CancellationToken ct = default);
    Task<IReadOnlyList<Sale>> GetRecentAsync(int count, CancellationToken ct = default);
    Task<IReadOnlyList<Sale>> GetTodayAsync(CancellationToken ct = default);
}

public class SaleRepository : Repository<Sale>, ISaleRepository
{
    public SaleRepository(AppDbContext db) : base(db) { }

    public async Task<Sale?> GetWithItemsAsync(int id, CancellationToken ct = default)
        => await Set
            .Include(s => s.Items).ThenInclude(i => i.Product)
            .Include(s => s.User)
            .Include(s => s.Customer)
            .FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<Sale?> GetByNumberAsync(string number, CancellationToken ct = default)
        => await Set.Include(s => s.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(s => s.Number == number, ct);

    public async Task<IReadOnlyList<Sale>> SearchAsync(
        DateTime? from, DateTime? to, int? userId, PaymentMethod? paymentMethod,
        SaleStatus? status, string? term, CancellationToken ct = default)
    {
        var query = Set
            .Include(s => s.Items)
            .Include(s => s.User)
            .Include(s => s.Customer)
            .AsNoTracking()
            .AsQueryable();

        if (from.HasValue)
        {
            var f = from.Value.Date;
            query = query.Where(s => s.Date >= f);
        }

        if (to.HasValue)
        {
            var t = to.Value.Date.AddDays(1).AddTicks(-1);
            query = query.Where(s => s.Date <= t);
        }

        if (userId.HasValue)
            query = query.Where(s => s.UserId == userId);

        if (paymentMethod == PaymentMethod.Card)
            query = query.Where(s => s.PaymentMethod == PaymentMethod.Card
                || s.PaymentMethod == PaymentMethod.DebitCard
                || s.PaymentMethod == PaymentMethod.CreditCard);
        else if (paymentMethod.HasValue)
            query = query.Where(s => s.PaymentMethod == paymentMethod);

        if (status.HasValue)
            query = query.Where(s => s.Status == status);

        if (!string.IsNullOrWhiteSpace(term))
        {
            var t = term.Trim();
            query = query.Where(s =>
                EF.Functions.Like(s.Number, $"%{t}%") ||
                (s.Customer != null && EF.Functions.Like(s.Customer.Name, $"%{t}%")) ||
                s.Items.Any(i => EF.Functions.Like(i.Description, $"%{t}%")));
        }

        return await query.OrderByDescending(s => s.Date).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Sale>> GetRecentAsync(int count, CancellationToken ct = default)
        => await Set.AsNoTracking()
            .Include(s => s.User)
            .Include(s => s.Customer)
            .OrderByDescending(s => s.Date)
            .Take(count)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Sale>> GetTodayAsync(CancellationToken ct = default)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        return await Set.AsNoTracking()
            .Include(s => s.Items)
            .Include(s => s.User)
            .Where(s => s.Date >= today && s.Date < tomorrow)
            .ToListAsync(ct);
    }
}