using MarketTracker.Application.Auth;
using MarketTracker.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketTracker.API.Controllers;

// AuthController = kayıt, giriş ve "ben kimim" endpoint'leri.
//   POST /api/auth/register   → yeni hesap, token döner
//   POST /api/auth/login      → giriş, token döner
//   GET  /api/auth/me         → token sahibinin bilgileri  [Authorize]
//
// Token aldıktan sonra korumalı endpoint'lere şu başlıkla istek atılır:
//   Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
[ApiController]
[Route("api/[controller]")]
public class AuthController(IAuthService authService, ICurrentUser currentUser) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.RegisterAsync(request, cancellationToken);
        return Ok(ApiResponse<AuthResponse>.Ok(result, "Hesap oluşturuldu."));
    }

    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(request, cancellationToken);
        return Ok(ApiResponse<AuthResponse>.Ok(result));
    }

    // [Authorize] → geçerli bir token olmadan bu endpoint'e erişilemez (401 döner).
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<UserDto>>> Me(CancellationToken cancellationToken)
    {
        var user = await authService.GetUserAsync(currentUser.Id, cancellationToken);
        return Ok(ApiResponse<UserDto>.Ok(user));
    }
}
