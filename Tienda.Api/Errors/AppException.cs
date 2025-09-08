namespace Tienda.Api.Errors;

public sealed class AppException : Exception
{
    public int StatusCode { get; }
    public string? Code { get; }

    public AppException(string message, int statusCode = 400, string? code = null, Exception? inner = null)
        : base(message, inner)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public static AppException NotFound(string message) => new(message, 404, "not_found");
    public static AppException Conflict(string message) => new(message, 409, "conflict");
    public static AppException Forbidden(string message) => new(message, 403, "forbidden");
}