using MarketTracker.Application.Alerts;
using MarketTracker.Application.Auth;
using MarketTracker.Application.Common.Exceptions;
using MarketTracker.Application.Prices;
using MarketTracker.Domain.Entities;
using MarketTracker.Domain.Enums;
using MarketTracker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MarketTracker.Infrastructure.Alerts;

// AlertService = kullanıcının fiyat alarmları (kurma, listeleme, silme).
// Alarmların ÇALMASI ise arka planda AlertCheckerService ile olur.
public class AlertService(AppDbContext db, ICurrentUser currentUser, IPriceService priceService) : IAlertService
{
    private const int MaxActiveAlertsPerUser = 50;

    private IQueryable<PriceAlert> MyAlerts => db.PriceAlerts.Where(a => a.UserId == currentUser.Id);

    public async Task<IReadOnlyList<AlertDto>> GetAsync(string? status, DateTime? triggeredSince, CancellationToken cancellationToken = default)
    {
        var query = MyAlerts.AsNoTracking();

        query = status?.ToLowerInvariant() switch
        {
            "active" => query.Where(a => a.IsActive),
            "triggered" => query.Where(a => !a.IsActive),
            null or "" => query,
            _ => throw new BadRequestException("status sadece 'active' ya da 'triggered' olabilir."),
        };

        if (triggeredSince is { } since)
        {
            var sinceUtc = since.ToUniversalTime();
            query = query.Where(a => a.TriggeredAt != null && a.TriggeredAt > sinceUtc);
        }

        var alerts = await query.OrderByDescending(a => a.Id).ToListAsync(cancellationToken);
        return alerts.Select(ToDto).ToList();
    }

    public async Task<AlertDto> CreateAsync(CreateAlertRequest request, CancellationToken cancellationToken = default)
    {
        var symbol = (request.Symbol ?? "").Trim().ToUpperInvariant();
        if (symbol.Length is 0 or > 32)
            throw new BadRequestException("Geçerli bir sembol gönder.");
        if (request.TargetPrice <= 0)
            throw new BadRequestException("Hedef fiyat 0'dan büyük olmalı.");

        if (await MyAlerts.CountAsync(a => a.IsActive, cancellationToken) >= MaxActiveAlertsPerUser)
            throw new BadRequestException($"En fazla {MaxActiveAlertsPerUser} aktif alarm kurulabilir.");

        var quote = (await priceService.GetPricesAsync([symbol], cancellationToken)).FirstOrDefault()
                    ?? throw new NotFoundException($"{symbol} için fiyat bulunamadı.");

        if (request.TargetPrice == quote.Price)
            throw new BadRequestException("Hedef fiyat şu anki fiyatla aynı. Biraz yukarı ya da aşağı bir değer gir.");

        // Güvenlik kontrolü: yazım hatası olabilir (ör. 59.980 yerine 59,98).
        if (request.TargetPrice < quote.Price * 0.5m || request.TargetPrice > quote.Price * 2m)
            throw new BadRequestException(
                $"Hedef fiyat ({request.TargetPrice}) şu anki fiyattan ({quote.Price}) çok uzak. Yazımı kontrol et.");

        var alert = new PriceAlert
        {
            UserId = currentUser.Id,
            Symbol = symbol,
            TargetPrice = request.TargetPrice,
            // Yön otomatik: hedef şu anki fiyattan yüksekse "üstüne çıkınca", düşükse "altına düşünce".
            Direction = request.TargetPrice > quote.Price ? AlertDirection.Above : AlertDirection.Below,
        };

        db.PriceAlerts.Add(alert);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(alert);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var alert = await MyAlerts.FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
                    ?? throw new NotFoundException("Alarm bulunamadı.");
        db.PriceAlerts.Remove(alert);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static AlertDto ToDto(PriceAlert a) =>
        new(a.Id, a.Symbol, a.TargetPrice, a.Direction, a.IsActive, a.CreatedAt, a.TriggeredAt);
}
