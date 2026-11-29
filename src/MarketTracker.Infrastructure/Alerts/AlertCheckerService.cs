using MarketTracker.Application.Prices;
using MarketTracker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MarketTracker.Infrastructure.Alerts;

// AlertCheckerService = ARKA PLAN SERVİSİ (BackgroundService).
//
// API çalıştığı sürece, HTTP isteklerinden bağımsız olarak, 30 saniyede bir:
//   1) Tüm kullanıcıların aktif alarmlarını al
//   2) Bu sembollerin fiyatlarını TEK istekte çek (önbellekli)
//   3) Hedefe ulaşanları "çaldı" olarak işaretle (IsActive = false, TriggeredAt = şimdi)
//
// İstemciler (Mac, telefon...) GET /api/alerts?status=triggered&triggeredSince=... ile
// "son baktığımdan beri çalan alarmlar"ı sorup kullanıcıya bildirim gösterir.
// Böylece uygulama kapalıyken çalan alarmlar da kaybolmaz.
public class AlertCheckerService(IServiceScopeFactory scopeFactory, ILogger<AlertCheckerService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // PeriodicTimer: her 30 sn'de bir uyanır; API kapanırken (stoppingToken) döngü biter.
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                await CheckAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break; // API kapanıyor
            }
            catch (Exception ex)
            {
                // Bir turda hata olursa (ör. veritabanı kapalı) servis ÖLMESİN; logla ve sonraki turu bekle.
                logger.LogWarning(ex, "Alarm kontrolü başarısız oldu, {Interval} sn sonra tekrar denenecek.", Interval.TotalSeconds);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task CheckAsync(CancellationToken cancellationToken)
    {
        // BackgroundService "Singleton" yaşar; AppDbContext ise "Scoped" (istek başına).
        // Bu yüzden her tur için kendimiz bir "scope" açıp DbContext'i oradan alıyoruz.
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var priceService = scope.ServiceProvider.GetRequiredService<IPriceService>();

        var activeAlerts = await db.PriceAlerts.Where(a => a.IsActive).ToListAsync(cancellationToken);
        if (activeAlerts.Count == 0) return;

        var symbols = activeAlerts.Select(a => a.Symbol).Distinct();
        var prices = (await priceService.GetPricesAsync(symbols, cancellationToken))
            .ToDictionary(q => q.Symbol, q => q.Price);

        var now = DateTime.UtcNow;
        var triggered = 0;

        foreach (var alert in activeAlerts)
        {
            if (prices.TryGetValue(alert.Symbol, out var price) && alert.IsTriggeredBy(price))
            {
                alert.MarkTriggered(now); // iş kuralı Domain'de (PriceAlert.cs)
                triggered++;
                logger.LogInformation("Alarm çaldı: #{AlertId} {Symbol} {Direction} {Target} (fiyat: {Price})",
                    alert.Id, alert.Symbol, alert.Direction, alert.TargetPrice, price);
            }
        }

        if (triggered > 0)
            await db.SaveChangesAsync(cancellationToken);
    }
}
