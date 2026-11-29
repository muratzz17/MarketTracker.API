namespace MarketTracker.Application.Auth;

// IAuthService = kayıt ve giriş işlemleri sözleşmesi.
// Uygulaması: Infrastructure/Auth/AuthService.cs
public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<UserDto> GetUserAsync(int userId, CancellationToken cancellationToken = default);
}

// ICurrentUser = "şu anki isteği yapan kullanıcı kim?"
// Token'ın içindeki kullanıcı Id'sini okur. Uygulaması API katmanında (HttpContext'e erişebildiği için).
// Servisler kullanıcıya özel veriyi (izleme listesi, alarmlar) bununla filtreler.
public interface ICurrentUser
{
    // Giriş yapılmamışsa UnauthorizedException fırlatır.
    int Id { get; }
}
