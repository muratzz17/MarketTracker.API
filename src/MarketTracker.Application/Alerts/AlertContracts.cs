using MarketTracker.Domain.Enums;

namespace MarketTracker.Application.Alerts;

public record AlertDto(
    int Id,
    string Symbol,
    decimal TargetPrice,
    AlertDirection Direction,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? TriggeredAt);

// POST /api/alerts  { "symbol": "THYAO.IS", "targetPrice": 320 }
// Yön (üstüne çıkınca / altına düşünce) şu anki fiyata göre OTOMATİK belirlenir.
public record CreateAlertRequest(string Symbol, decimal TargetPrice);

public interface IAlertService
{
    // status: "active" (kurulu), "triggered" (çalmış) ya da null (hepsi)
    // triggeredSince: istemci "son baktığımdan beri çalanlar" diye sorabilsin (bildirim göstermek için)
    Task<IReadOnlyList<AlertDto>> GetAsync(string? status, DateTime? triggeredSince, CancellationToken cancellationToken = default);
    Task<AlertDto> CreateAsync(CreateAlertRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
