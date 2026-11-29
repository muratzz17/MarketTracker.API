using MarketTracker.Application.Common;
using MarketTracker.Application.Portfolio;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketTracker.API.Controllers;

// PortfolioController = portföy özeti (toplam değer TL, kâr/zarar, pozisyonlar).
//   GET /api/portfolio
// Pozisyon eklemek/değiştirmek için: PUT /api/watchlist/{symbol}/position
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class PortfolioController(IPortfolioService portfolio) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PortfolioSummaryDto>>> Get(CancellationToken cancellationToken)
        => Ok(ApiResponse<PortfolioSummaryDto>.Ok(await portfolio.GetSummaryAsync(cancellationToken)));
}
