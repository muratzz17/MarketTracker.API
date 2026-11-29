using MarketTracker.Application.Alerts;
using MarketTracker.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketTracker.API.Controllers;

// AlertsController = fiyat alarmları.
//   GET    /api/alerts?status=active                                  → kurulu alarmlar
//   GET    /api/alerts?status=triggered&triggeredSince=2026-12-05T10:00:00Z → o zamandan beri çalanlar
//   POST   /api/alerts      { "symbol": "THYAO.IS", "targetPrice": 320 }  → kur (yön otomatik)
//   DELETE /api/alerts/{id}                                           → sil
//
// Alarmlar sunucuda, arka planda (AlertCheckerService) kontrol edilir.
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AlertsController(IAlertService alerts) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AlertDto>>>> Get(
        [FromQuery] string? status, [FromQuery] DateTime? triggeredSince, CancellationToken cancellationToken)
        => Ok(ApiResponse<IReadOnlyList<AlertDto>>.Ok(await alerts.GetAsync(status, triggeredSince, cancellationToken)));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<AlertDto>>> Create(CreateAlertRequest request, CancellationToken cancellationToken)
    {
        var alert = await alerts.CreateAsync(request, cancellationToken);
        return Ok(ApiResponse<AlertDto>.Ok(alert, "Alarm kuruldu."));
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(int id, CancellationToken cancellationToken)
    {
        await alerts.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { }, "Alarm silindi."));
    }
}
