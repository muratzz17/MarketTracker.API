namespace MarketTracker.Application.Auth;

// ── Kimlik doğrulama DTO'ları ──

// POST /api/auth/register  gövdesi:  { "email": "...", "password": "...", "displayName": "Murat" }
public record RegisterRequest(string Email, string Password, string? DisplayName);

// POST /api/auth/login     gövdesi:  { "email": "...", "password": "..." }
public record LoginRequest(string Email, string Password);

// Kullanıcı bilgisi (şifre hash'i ASLA dışarı verilmez).
public record UserDto(int Id, string Email, string? DisplayName);

// Kayıt/giriş başarılı olunca dönen cevap:
//   token     → sonraki isteklerde "Authorization: Bearer <token>" başlığıyla gönderilir
//   expiresAt → token'ın geçerlilik süresi (bitince tekrar giriş yapılır)
public record AuthResponse(string Token, DateTime ExpiresAt, UserDto User);
