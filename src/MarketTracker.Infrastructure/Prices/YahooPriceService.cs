using System.Net.Http.Json;
using MarketTracker.Application.Prices;

namespace MarketTracker.Infrastructure.Prices;

// YahooPriceService = IPriceService'in Yahoo Finance'ten veri çeken uygulaması.
// (Mac uygulamasındaki servisin sunucu tarafına taşınmış hali.)
//
// Yahoo sembolleri:
//   Kripto → BTC-USD     Döviz → USDTRY=X     Altın (ons) → GC=F
//   BIST   → THYAO.IS    Global hisse → AAPL
//   Gram altın/gümüş → GRAM-ALTIN / GRAM-GUMUS (Yahoo'da yok, bizim hesapladığımız özel semboller)
public class YahooPriceService : IPriceService
{
    private readonly HttpClient _http;

    // HttpClient'ı DI veriyor (DependencyInjection.cs → AddHttpClient<YahooPriceService>).
    // "Typed client": adresi ve başlıkları (User-Agent) orada bir kere ayarlanmış HttpClient.
    public YahooPriceService(HttpClient http)
    {
        _http = http;
    }

    // ── Yahoo'nun "chart" cevabının bize lazım olan kısmı (JSON'u record'larla taklit ediyoruz) ──
    private record ChartResponse(ChartBody Chart);
    private record ChartBody(List<ChartResult>? Result);
    private record ChartResult(ChartMeta Meta, ChartIndicators? Indicators);
    private record ChartMeta(
        string Symbol,
        decimal RegularMarketPrice,
        decimal? ChartPreviousClose,
        string? Currency,
        string? LongName,
        string? ShortName);
    private record ChartIndicators(List<ChartQuoteData>? Quote);
    private record ChartQuoteData(List<decimal?>? Close);

    public async Task<IReadOnlyList<PriceQuoteDto>> GetPricesAsync(IEnumerable<string> symbols, CancellationToken cancellationToken = default)
    {
        var symbolList = symbols.ToList();

        // Tüm sembolleri AYNI ANDA iste (sırayla beklemek yerine). Hatalı olanlar null döner, atılır.
        var results = await Task.WhenAll(symbolList.Select(s => TryGetOneAsync(s, cancellationToken)));
        return results.OfType<PriceQuoteDto>().ToList();
    }

    private async Task<PriceQuoteDto?> TryGetOneAsync(string symbol, CancellationToken ct)
    {
        try
        {
            if (GramMetals.TryGetValue(symbol, out var metal))
                return await GetGramPriceAsync(symbol, metal.OunceSymbol, metal.Name, ct);

            return await GetOneAsync(symbol, ct);
        }
        catch (OperationCanceledException)
        {
            throw; // iptal edildiyse yukarıya ilet
        }
        catch
        {
            return null; // bu sembol alınamadı; diğerleri yine dönsün
        }
    }

    private async Task<PriceQuoteDto> GetOneAsync(string symbol, CancellationToken ct)
    {
        // Bugünün 15 dakikalık verisi (mini grafik için)
        var result = await FetchChartAsync(symbol, "1d", "15m", ct);
        var meta = result.Meta;
        var history = ExtractHistory(result);

        // Piyasa bugün kapalıysa (hafta sonu) son 5 günün saatlik verisini kullan.
        if (history.Count < 2)
            history = ExtractHistory(await FetchChartAsync(symbol, "5d", "1h", ct));

        return CreateDto(symbol, meta.LongName ?? meta.ShortName, meta.RegularMarketPrice,
            meta.ChartPreviousClose, meta.Currency, history);
    }

    // ── Gram altın / gram gümüş: ons fiyatı (USD) × dolar kuru ÷ 31,1035 (PriceMath.cs) ──
    private static readonly Dictionary<string, (string OunceSymbol, string Name)> GramMetals = new()
    {
        ["GRAM-ALTIN"] = ("GC=F", "Gram Altın"),
        ["GRAM-GUMUS"] = ("SI=F", "Gram Gümüş"),
    };

    private async Task<PriceQuoteDto> GetGramPriceAsync(string symbol, string ounceSymbol, string name, CancellationToken ct)
    {
        var ounceTask = GetOneAsync(ounceSymbol, ct);
        var usdTryTask = GetOneAsync("USDTRY=X", ct);
        await Task.WhenAll(ounceTask, usdTryTask);

        var ounce = ounceTask.Result;
        var usdTry = usdTryTask.Result;

        var price = PriceMath.GramFromOunce(ounce.Price, usdTry.Price);

        // Dünkü gram fiyatı = dünkü ons × dünkü kur (ikisi de varsa)
        decimal? previousClose = ounce.PreviousClose is { } po && usdTry.PreviousClose is { } pr
            ? PriceMath.GramFromOunce(po, pr)
            : null;

        // Grafik: ons grafiğini bugünkü kurla TL'ye çevir
        var history = ounce.History.Select(p => PriceMath.GramFromOunce(p, usdTry.Price)).ToList();

        return CreateDto(symbol, name, price, previousClose, "TRY", history);
    }

    // DTO'yu oluştur:
    //   - % değişimi sunucuda hesapla ki her istemci aynı sonucu göstersin
    //   - tüm fiyatları anlamlı basamağa yuvarla (JSON gereksiz uzun ondalıklarla şişmesin)
    private static PriceQuoteDto CreateDto(string symbol, string? name, decimal price, decimal? previousClose,
        string? currency, List<decimal> history)
    {
        var changePercent = PriceMath.ChangePercent(price, previousClose);

        return new PriceQuoteDto(
            symbol,
            name,
            PriceMath.Round(price),
            previousClose is { } pc ? PriceMath.Round(pc) : null,
            changePercent,
            currency,
            history.Select(PriceMath.Round).ToList(),
            DateTime.UtcNow);
    }

    private async Task<ChartResult> FetchChartAsync(string symbol, string range, string interval, CancellationToken ct)
    {
        var url = $"v8/finance/chart/{Uri.EscapeDataString(symbol)}?range={range}&interval={interval}";
        var response = await _http.GetFromJsonAsync<ChartResponse>(url, ct);

        return response?.Chart.Result?.FirstOrDefault()
               ?? throw new InvalidOperationException($"{symbol} için veri gelmedi.");
    }

    private static List<decimal> ExtractHistory(ChartResult result) =>
        result.Indicators?.Quote?.FirstOrDefault()?.Close?.OfType<decimal>().ToList()
        ?? new List<decimal>();
}
