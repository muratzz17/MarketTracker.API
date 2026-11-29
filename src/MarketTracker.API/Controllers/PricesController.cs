using MarketTracker.Application.Common;
using MarketTracker.Application.Common.Exceptions;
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
//
// DİKKAT: Burada try/catch YOK. Hata durumunda exception fırlatıyoruz;
// ExceptionHandlingMiddleware yakalayıp ApiResponse kalıbında cevap veriyor.
[ApiController]
[Route("api/[controller]")]
public class PricesController(IPriceService priceService) : ControllerBase
{
    // Tek istekte en fazla kaç sembol istenebilsin (kötüye kullanımı önlemek için).
    public const int MaxSymbols = 30;

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PriceQuoteDto>>>> GetMany(
        [FromQuery] string? symbols, // "?" = zorunlu değil; eksikse kendi Türkçe mesajımızı verelim
        CancellationToken cancellationToken)
    {
        var list = ParseSymbols(symbols);

        if (list.Count == 0)
            throw new BadRequestException("En az bir sembol gönder. Örnek: ?symbols=BTC-USD,THYAO.IS");

        if (list.Count > MaxSymbols)
            throw new BadRequestException($"Tek istekte en fazla {MaxSymbols} sembol istenebilir.");

        var quotes = await priceService.GetPricesAsync(list, cancellationToken);

        // Bulunamayan semboller varsa mesajda belirt (bulunanlar yine döner).
        var missing = list.Except(quotes.Select(q => q.Symbol)).ToList();
        var message = missing.Count > 0 ? $"Bulunamayan semboller: {string.Join(", ", missing)}" : null;

        return Ok(ApiResponse<IReadOnlyList<PriceQuoteDto>>.Ok(quotes, message));
    }

    [HttpGet("{symbol}")]
    public async Task<ActionResult<ApiResponse<PriceQuoteDto>>> GetOne(string symbol, CancellationToken cancellationToken)
    {
        var quote = (await priceService.GetPricesAsync([symbol.ToUpperInvariant()], cancellationToken))
            .FirstOrDefault();

        if (quote is null)
            throw new NotFoundException($"{symbol} için fiyat bulunamadı.");

        return Ok(ApiResponse<PriceQuoteDto>.Ok(quote));
    }

    // "btc-usd, THYAO.IS ,," → ["BTC-USD", "THYAO.IS"]   (boşlukları at, büyük harf, tekrarları sil)
    // public static: unit testte doğrudan test edilebilsin diye.
    public static List<string> ParseSymbols(string? symbols) =>
        (symbols ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => s.ToUpperInvariant())
            .Distinct()
            .ToList();
}
