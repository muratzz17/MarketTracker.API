namespace MarketTracker.Application.Common;

// ApiResponse<T> = API'nin TÜM cevaplarının ortak kalıbı (API Response Pattern).
//
// Başarılı:                                Hatalı:
// {                                        {
//   "success": true,                         "success": false,
//   "data": [ ... ],                         "data": null,
//   "message": null,                         "message": "Sembol bulunamadı.",
//   "errors": null                           "errors": [ "XYZ geçersiz" ]
// }                                        }
//
// Neden? İstemci (Mac, Windows, Android, iPhone) her cevabı AYNI şekilde okur:
// önce "success"e bakar, true ise "data"yı kullanır, false ise "message"ı gösterir.
public class ApiResponse<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public string? Message { get; init; }
    public List<string>? Errors { get; init; }

    // Kısa yollar: ApiResponse<X>.Ok(veri)  /  ApiResponse<X>.Fail("mesaj")
    public static ApiResponse<T> Ok(T data, string? message = null) =>
        new() { Success = true, Data = data, Message = message };

    public static ApiResponse<T> Fail(string message, List<string>? errors = null) =>
        new() { Success = false, Message = message, Errors = errors };
}
