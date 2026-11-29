namespace MarketTracker.Application.Prices;

// PriceQuoteDto = API'nin istemciye gönderdiği fiyat bilgisi (DTO = Data Transfer Object).
// DTO: sadece veri taşır, mantık içermez. JSON'a çevrilip istemciye gider:
//
// {
//   "symbol": "THYAO.IS",
//   "name": "Türk Hava Yollari A.O.",
//   "price": 314.0,
//   "previousClose": 309.75,
//   "changePercent": 1.37,
//   "currency": "TRY",
//   "history": [310.1, 311.4, ...],
//   "fetchedAt": "2026-11-29T19:45:00Z"
// }
public record PriceQuoteDto(
    string Symbol,
    string? Name,
    decimal Price,
    decimal? PreviousClose,
    decimal? ChangePercent,
    string? Currency,
    IReadOnlyList<decimal> History,
    DateTime FetchedAt);
