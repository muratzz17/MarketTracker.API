namespace MarketTracker.Application.Prices;

// IPriceService = "fiyatları getir" sözleşmesi.
// Application katmanında TANIMLANIR, Infrastructure katmanında UYGULANIR (YahooPriceService).
// Controller bu arayüzü kullanır; fiyatın Yahoo'dan mı başka yerden mi geldiğini bilmez.
// (Onion mimarisinin özü: iç katmanlar dış katmanları bilmez — Dependency Inversion.)
public interface IPriceService
{
    // CancellationToken: istemci bağlantıyı keserse (sayfayı kapatırsa) Yahoo'ya giden isteği de iptal et.
    Task<IReadOnlyList<PriceQuoteDto>> GetPricesAsync(IEnumerable<string> symbols, CancellationToken cancellationToken = default);
}
