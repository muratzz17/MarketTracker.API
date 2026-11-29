using MarketTracker.Application.Prices;

namespace MarketTracker.Application.Watchlist;

// ── DTO'lar ──

// İzleme listesindeki bir kayıt. Quote: includePrices=true istenirse güncel fiyat bilgisi de gelir.
public record WatchlistItemDto(
    int Id,
    string Symbol,
    int SortOrder,
    bool IsFavorite,
    decimal? Quantity,
    decimal? AverageCost,
    PriceQuoteDto? Quote);

public record AddWatchlistItemRequest(string Symbol);
public record SetFavoriteRequest(bool IsFavorite);
public record SetPositionRequest(decimal? Quantity, decimal? AverageCost); // ikisi de null → portföyden çıkar
public record ReorderWatchlistRequest(List<string> Symbols);                // yeni sıraya göre semboller

// ── Sözleşme ──
// Tüm metotlar O ANKİ KULLANICININ listesi üzerinde çalışır (ICurrentUser).
public interface IWatchlistService
{
    Task<IReadOnlyList<WatchlistItemDto>> GetAsync(bool includePrices, CancellationToken cancellationToken = default);
    Task<WatchlistItemDto> AddAsync(string symbol, CancellationToken cancellationToken = default);
    Task RemoveAsync(string symbol, CancellationToken cancellationToken = default);
    Task<WatchlistItemDto> SetFavoriteAsync(string symbol, bool isFavorite, CancellationToken cancellationToken = default);
    Task<WatchlistItemDto> SetPositionAsync(string symbol, decimal? quantity, decimal? averageCost, CancellationToken cancellationToken = default);
    Task ReorderAsync(IReadOnlyList<string> symbols, CancellationToken cancellationToken = default);
}
