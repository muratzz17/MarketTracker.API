using MarketTracker.Application.Auth;
using MarketTracker.Application.Common.Exceptions;
using MarketTracker.Application.Prices;
using MarketTracker.Application.Watchlist;
using MarketTracker.Domain.Entities;
using MarketTracker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MarketTracker.Infrastructure.Watchlist;

// WatchlistService = kullanıcının izleme listesi (ve portföy bilgileri).
// Her sorgu "WHERE UserId = <giriş yapan kullanıcı>" ile filtrelenir → kimse başkasının listesini göremez.
public class WatchlistService(AppDbContext db, ICurrentUser currentUser, IPriceService priceService) : IWatchlistService
{
    private const int MaxItemsPerUser = 100;

    // Sadece bu kullanıcının kayıtları (tüm sorguların başlangıç noktası).
    private IQueryable<WatchlistItem> MyItems => db.WatchlistItems.Where(w => w.UserId == currentUser.Id);

    public async Task<IReadOnlyList<WatchlistItemDto>> GetAsync(bool includePrices, CancellationToken cancellationToken = default)
    {
        var items = await MyItems
            .AsNoTracking() // sadece okuyacağız, değişiklik takibine gerek yok (daha hızlı)
            .OrderBy(w => w.SortOrder).ThenBy(w => w.Id)
            .ToListAsync(cancellationToken);

        if (!includePrices || items.Count == 0)
            return items.Select(w => ToDto(w, null)).ToList();

        // Fiyatları TEK istekte al (önbellekli servis), sonra her kayda eşle.
        var quotes = await priceService.GetPricesAsync(items.Select(w => w.Symbol), cancellationToken);
        var bySymbol = quotes.ToDictionary(q => q.Symbol);

        return items.Select(w => ToDto(w, bySymbol.GetValueOrDefault(w.Symbol))).ToList();
    }

    public async Task<WatchlistItemDto> AddAsync(string symbol, CancellationToken cancellationToken = default)
    {
        symbol = NormalizeSymbol(symbol);

        if (await MyItems.AnyAsync(w => w.Symbol == symbol, cancellationToken))
            throw new ConflictException($"{symbol} zaten izleme listende.");

        var count = await MyItems.CountAsync(cancellationToken);
        if (count >= MaxItemsPerUser)
            throw new BadRequestException($"İzleme listesine en fazla {MaxItemsPerUser} sembol eklenebilir.");

        // Sembol gerçekten var mı? Yanlış sembolü kaydetmeyelim.
        var quote = (await priceService.GetPricesAsync([symbol], cancellationToken)).FirstOrDefault()
                    ?? throw new NotFoundException($"{symbol} için fiyat bulunamadı. Sembolü kontrol et.");

        var maxOrder = count == 0 ? 0 : await MyItems.MaxAsync(w => w.SortOrder, cancellationToken);

        var item = new WatchlistItem
        {
            UserId = currentUser.Id,
            Symbol = symbol,
            SortOrder = maxOrder + 1,
        };

        db.WatchlistItems.Add(item);
        await db.SaveChangesAsync(cancellationToken);

        return ToDto(item, quote);
    }

    public async Task RemoveAsync(string symbol, CancellationToken cancellationToken = default)
    {
        var item = await FindAsync(symbol, cancellationToken);
        db.WatchlistItems.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<WatchlistItemDto> SetFavoriteAsync(string symbol, bool isFavorite, CancellationToken cancellationToken = default)
    {
        var item = await FindAsync(symbol, cancellationToken);
        item.IsFavorite = isFavorite;
        await db.SaveChangesAsync(cancellationToken); // EF Core değişikliği fark eder → UPDATE (UpdatedAt otomatik)
        return ToDto(item, null);
    }

    public async Task<WatchlistItemDto> SetPositionAsync(string symbol, decimal? quantity, decimal? averageCost, CancellationToken cancellationToken = default)
    {
        if (quantity is < 0 || averageCost is < 0)
            throw new BadRequestException("Miktar ve alış fiyatı negatif olamaz.");

        var item = await FindAsync(symbol, cancellationToken);

        // Miktar 0 ya da boş → portföyden çıkar (kayıt izleme listesinde kalır).
        if (quantity is not > 0)
        {
            quantity = null;
            averageCost = null;
        }

        item.Quantity = quantity;
        item.AverageCost = averageCost is > 0 ? averageCost : null;
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(item, null);
    }

    public async Task ReorderAsync(IReadOnlyList<string> symbols, CancellationToken cancellationToken = default)
    {
        var items = await MyItems.ToListAsync(cancellationToken);
        var order = symbols.Select(NormalizeSymbol).ToList();

        // Gönderilen sıradakiler 1, 2, 3... ; listede olup gönderilmeyenler sona.
        var next = 1;
        foreach (var symbol in order)
        {
            var item = items.FirstOrDefault(w => w.Symbol == symbol);
            if (item is not null) item.SortOrder = next++;
        }
        foreach (var item in items.Where(w => !order.Contains(w.Symbol)).OrderBy(w => w.SortOrder))
            item.SortOrder = next++;

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<WatchlistItem> FindAsync(string symbol, CancellationToken cancellationToken)
    {
        symbol = NormalizeSymbol(symbol);
        return await MyItems.FirstOrDefaultAsync(w => w.Symbol == symbol, cancellationToken)
               ?? throw new NotFoundException($"{symbol} izleme listende yok.");
    }

    private static string NormalizeSymbol(string symbol)
    {
        var s = (symbol ?? "").Trim().ToUpperInvariant();
        if (s.Length is 0 or > 32)
            throw new BadRequestException("Geçerli bir sembol gönder (ör. BTC-USD, THYAO.IS).");
        return s;
    }

    private static WatchlistItemDto ToDto(WatchlistItem w, PriceQuoteDto? quote) =>
        new(w.Id, w.Symbol, w.SortOrder, w.IsFavorite, w.Quantity, w.AverageCost, quote);
}
