using MarketTracker.Application.Auth;
using MarketTracker.Application.Portfolio;
using MarketTracker.Application.Prices;
using MarketTracker.Infrastructure.Persistence;
using MarketTracker.Infrastructure.Prices;
using Microsoft.EntityFrameworkCore;

namespace MarketTracker.Infrastructure.Portfolio;

// PortfolioService = kullanıcının portföyünü hesaplar.
// Farklı para birimlerindeki pozisyonlar (THYAO ₺, AAPL $, ...) güncel kurla TL'ye çevrilip toplanır.
public class PortfolioService(AppDbContext db, ICurrentUser currentUser, IPriceService priceService) : IPortfolioService
{
    // Para birimi → TL kuru için kullanılacak Yahoo sembolü.
    private static readonly Dictionary<string, string> RateSymbols = new()
    {
        ["USD"] = "USDTRY=X",
        ["EUR"] = "EURTRY=X",
        ["GBP"] = "GBPTRY=X",
    };

    public async Task<PortfolioSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        // Miktarı girilmiş kayıtlar = pozisyonlar
        var positions = await db.WatchlistItems
            .AsNoTracking()
            .Where(w => w.UserId == currentUser.Id && w.Quantity > 0)
            .OrderBy(w => w.SortOrder)
            .ToListAsync(cancellationToken);

        if (positions.Count == 0)
            return new PortfolioSummaryDto(0, null, null, null, []);

        // Pozisyonların fiyatları + kurlar → TEK istek
        var symbols = positions.Select(p => p.Symbol).Concat(RateSymbols.Values).Distinct();
        var quotes = (await priceService.GetPricesAsync(symbols, cancellationToken)).ToDictionary(q => q.Symbol);

        // Para birimi → TL kuru tablosu (TL'nin kuru 1)
        var rates = new Dictionary<string, decimal> { ["TRY"] = 1m };
        foreach (var (currency, rateSymbol) in RateSymbols)
            if (quotes.TryGetValue(rateSymbol, out var rate)) rates[currency] = rate.Price;

        var result = new List<PortfolioPositionDto>();
        decimal totalValueTry = 0, totalCostTry = 0, costedValueTry = 0;

        foreach (var position in positions)
        {
            // Fiyatı gelmeyen ya da kuru bilinmeyen pozisyonları atla (toplamı bozmasın).
            if (!quotes.TryGetValue(position.Symbol, out var quote)) continue;
            var currency = quote.Currency ?? "USD";
            if (!rates.TryGetValue(currency, out var rateToTry)) continue;

            var quantity = position.Quantity!.Value;
            var value = quantity * quote.Price;
            var valueTry = value * rateToTry;
            totalValueTry += valueTry;

            decimal? profit = null, profitPercent = null;
            if (position.AverageCost is > 0 and var cost)
            {
                var costValue = quantity * cost;
                profit = value - costValue;
                profitPercent = Math.Round(profit.Value / costValue * 100, 2);

                totalCostTry += costValue * rateToTry;
                costedValueTry += valueTry;
            }

            result.Add(new PortfolioPositionDto(
                position.Symbol, quote.Name, quantity, position.AverageCost, quote.Price, currency,
                PriceMath.Round(value), PriceMath.Round(valueTry),
                profit is { } p ? PriceMath.Round(p) : null, profitPercent));
        }

        // Kâr/zarar sadece alış fiyatı girilmiş pozisyonlar üzerinden
        decimal? totalProfit = totalCostTry > 0 ? costedValueTry - totalCostTry : null;
        decimal? totalProfitPercent = totalProfit is { } tp ? Math.Round(tp / totalCostTry * 100, 2) : null;

        return new PortfolioSummaryDto(
            PriceMath.Round(totalValueTry),
            totalCostTry > 0 ? PriceMath.Round(totalCostTry) : null,
            totalProfit is { } t ? PriceMath.Round(t) : null,
            totalProfitPercent,
            result);
    }
}
