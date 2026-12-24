namespace EkipGorevApi.Errors;

// İstemciye durum kodu ve nedeniyle birlikte dönecek hatalar için kullanılır.
public class ApiException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}