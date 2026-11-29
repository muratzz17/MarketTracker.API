using MarketTracker.Application.Common;
using MarketTracker.Application.Watchlist;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketTracker.API.Controllers;

// WatchlistController = giriş yapan kullanıcının izleme listesi.
//   GET    /api/watchlist?includePrices=true      → liste (+ güncel fiyatlar)
//   POST   /api/watchlist                         → { "symbol": "THYAO.IS" } ekle
//   DELETE /api/watchlist/{symbol}                → sil
//   PUT    /api/watchlist/{symbol}/favorite       → { "isFavorite": true }
//   PUT    /api/watchlist/{symbol}/position       → { "quantity": 20, "averageCost": 312 }  (portföy)
//   PUT    /api/watchlist/order                   → { "symbols": ["BTC-USD", "THYAO.IS", ...] }
//
// [Authorize] sınıfın üstünde → TÜM endpoint'ler token ister.
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class WatchlistController(IWatchlistService watchlist) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<WatchlistItemDto>>>> Get(
        [FromQuery] bool includePrices = true, CancellationToken cancellationToken = default)
        => Ok(ApiResponse<IReadOnlyList<WatchlistItemDto>>.Ok(await watchlist.GetAsync(includePrices, cancellationToken)));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<WatchlistItemDto>>> Add(AddWatchlistItemRequest request, CancellationToken cancellationToken)
    {
        var item = await watchlist.AddAsync(request.Symbol, cancellationToken);
        return Ok(ApiResponse<WatchlistItemDto>.Ok(item, $"{item.Symbol} eklendi."));
    }

    [HttpDelete("{symbol}")]
    public async Task<ActionResult<ApiResponse<object>>> Remove(string symbol, CancellationToken cancellationToken)
    {
        await watchlist.RemoveAsync(symbol, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { }, $"{symbol.ToUpperInvariant()} kaldırıldı."));
    }

    [HttpPut("{symbol}/favorite")]
    public async Task<ActionResult<ApiResponse<WatchlistItemDto>>> SetFavorite(string symbol, SetFavoriteRequest request, CancellationToken cancellationToken)
        => Ok(ApiResponse<WatchlistItemDto>.Ok(await watchlist.SetFavoriteAsync(symbol, request.IsFavorite, cancellationToken)));

    [HttpPut("{symbol}/position")]
    public async Task<ActionResult<ApiResponse<WatchlistItemDto>>> SetPosition(string symbol, SetPositionRequest request, CancellationToken cancellationToken)
        => Ok(ApiResponse<WatchlistItemDto>.Ok(await watchlist.SetPositionAsync(symbol, request.Quantity, request.AverageCost, cancellationToken)));

    [HttpPut("order")]
    public async Task<ActionResult<ApiResponse<object>>> Reorder(ReorderWatchlistRequest request, CancellationToken cancellationToken)
    {
        await watchlist.ReorderAsync(request.Symbols ?? [], cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { }, "Sıralama kaydedildi."));
    }
}
