namespace MarketTracker.Application.Portfolio;

// Portföy özeti: tüm pozisyonlar güncel kurlarla TL'ye çevrilip toplanır.
//
// {
//   "totalValueTry": 6381.49,
//   "totalCostTry": 6341.10,
//   "profitTry": 40.39,
//   "profitPercent": 0.64,
//   "positions": [ { "symbol": "THYAO.IS", "quantity": 20, "valueTry": 6280.0, ... } ]
// }
public record PortfolioSummaryDto(
    decimal TotalValueTry,
    decimal? TotalCostTry,       // alış fiyatı girilmiş pozisyonların toplam maliyeti
    decimal? ProfitTry,          // alış fiyatı girilmiş pozisyonların kâr/zararı
    decimal? ProfitPercent,
    IReadOnlyList<PortfolioPositionDto> Positions);

public record PortfolioPositionDto(
    string Symbol,
    string? Name,
    decimal Quantity,
    decimal? AverageCost,
    decimal Price,
    string? Currency,
    decimal Value,               // kendi para biriminde (ör. $)
    decimal ValueTry,            // TL karşılığı
    decimal? Profit,             // kendi para biriminde
    decimal? ProfitPercent);

public interface IPortfolioService
{
    Task<PortfolioSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
}
