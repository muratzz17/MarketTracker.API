namespace MarketTracker.Application.Common.Exceptions;

// AppException = BİZİM fırlattığımız, "beklenen" hataların ortak atası.
//
// Fikir: Controller ya da servis bir sorun gördüğünde (ör. sembol yok, parametre eksik)
// cevabı kendisi hazırlamaz; uygun exception'ı FIRLATIR. ExceptionHandlingMiddleware yakalar,
// doğru HTTP durum kodu ve ApiResponse kalıbıyla istemciye döner.
// Böylece hata cevabı üretme işi TEK bir yerde toplanır.
//
// StatusCode int tutuyoruz (400, 404...) çünkü Application katmanı ASP.NET'e bağımlı olmamalı.
//
// "(string message, int statusCode, ...)" sınıf başlığında → C# 12 primary constructor.
public abstract class AppException(string message, int statusCode, List<string>? errors = null)
    : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public List<string>? Errors { get; } = errors;
}

// 400 Bad Request → istemci hatalı/eksik istek gönderdi.
public class BadRequestException(string message, List<string>? errors = null)
    : AppException(message, 400, errors);

// 404 Not Found → istenen şey bulunamadı.
public class NotFoundException(string message)
    : AppException(message, 404);

// 401 Unauthorized → kimlik doğrulanamadı (yanlış şifre, geçersiz/eksik token).
public class UnauthorizedException(string message)
    : AppException(message, 401);

// 409 Conflict → çakışma (ör. bu e-postayla zaten kayıtlı bir kullanıcı var).
public class ConflictException(string message)
    : AppException(message, 409);
