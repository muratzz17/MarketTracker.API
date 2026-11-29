using MarketTracker.Application.Common;
using MarketTracker.Application.Prices;
using Microsoft.AspNetCore.Mvc;

namespace MarketTracker.API.Controllers;

// PricesController = fiyat endpoint'leri.
//   GET /api/prices?symbols=BTC-USD,THYAO.IS,GRAM-ALTIN   → birden çok sembol
//   GET /api/prices/BTC-USD                               → tek sembol
//
// [ApiController]: model doğrulama, [FromQuery] gibi kolaylıkları açar.
// [Route("api/[controller]")]: adres = api/ + sınıf adından "Controller" atılmış hali → api/prices
//
// "PricesController(IPriceService priceService)" → C# 12 "primary constructor":
// constructor'ı ayrıca yazmadan servisi doğrudan sınıf başlığında alıyoruz (DI verir).
[ApiController]
[Route("api/[controller]")]
public class PricesController(IPriceService priceService) : ControllerBase
{
    // Tek istekte en fazla kaç sembol istenebilsin (kötüye kullanımı önlemek için).
    private const int MaxSymbols = 30;

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PriceQuoteDto>>>> GetMany(
        [FromQuery] string symbols,
        CancellationToken cancellationToken)
    {
        // "btc-usd, THYAO.IS ,," → ["BTC-USD", "THYAO.IS"]
        var list = symbols
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => s.ToUpperInvariant())
            .Distinct()
            .ToList();

        if (list.Count == 0)
            return BadRequest(ApiResponse<IReadOnlyList<PriceQuoteDto>>.Fail("En az bir sembol gönder. Örnek: ?symbols=BTC-USD,THYAO.IS"));

        if (list.Count > MaxSymbols)
            return BadRequest(ApiResponse<IReadOnlyList<PriceQuoteDto>>.Fail($"Tek istekte en fazla {MaxSymbols} sembol istenebilir."));

        var quotes = await priceService.GetPricesAsync(list, cancellationToken);

        // Bulunamayan semboller varsa mesajda belirt (bulunanlar yine döner).
        var missing = list.Except(quotes.Select(q => q.Symbol)).ToList();
        var message = missing.Count > 0 ? $"Bulunamayan semboller: {string.Join(", ", missing)}" : null;

        return Ok(ApiResponse<IReadOnlyList<PriceQuoteDto>>.Ok(quotes, message));
    }

    [HttpGet("{symbol}")]
    public async Task<ActionResult<ApiResponse<PriceQuoteDto>>> GetOne(string symbol, CancellationToken cancellationToken)
    {
        var quote = (await priceService.GetPricesAsync([symbol.ToUpperInvariant()], cancellationToken)).FirstOrDefault();

        return quote is null
            ? NotFound(ApiResponse<PriceQuoteDto>.Fail($"{symbol} için fiyat bulunamadı."))
            : Ok(ApiResponse<PriceQuoteDto>.Ok(quote));
    }
}
