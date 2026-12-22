using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vote.WebApi.Common.Models;

public class PaginationMeta(int page, int pageSize, int totalCount)
{
    public int Page { get; init; } = page;
    public int PageSize { get; init; } = pageSize;
    public int TotalCount { get; init; } = totalCount;
    public int TotalPages => (int)(((long)TotalCount + PageSize - 1) / PageSize);
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}

public class ApiResponse
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public string Status { get; set; } = string.Empty;
    public int StatusCode { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Message { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Errors { get; set; }

    // Sukses tanpa data (hanya message, misal Delete / Logout)
    public static ApiResponse Ok(string message, int statusCode = StatusCodes.Status200OK) => new()
    {
        Status = "success",
        StatusCode = statusCode,
        Message = message
    };

    // Error response (dipakai oleh ExceptionMiddleware)
    public static ApiResponse Fail(
        string message,
        int statusCode = StatusCodes.Status400BadRequest,
        object? errors = null) => new()
    {
        Status = "error",
        StatusCode = statusCode,
        Message = message,
        Errors = errors
    };

    public override string ToString()
    {
        return JsonSerializer.Serialize(this, GetType(), JsonOptions);
    }
}

public class ApiResponse<T> : ApiResponse
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public T? Data { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PaginationMeta? Meta { get; set; }

    // Sukses dengan data (message opsional)
    public static ApiResponse<T> Ok(
        T? data,
        string? message = null,
        int statusCode = StatusCodes.Status200OK) => new()
    {
        Status = "success",
        StatusCode = statusCode,
        Message = message,
        Data = data
    };

    // Sukses dengan data + pagination meta
    public static ApiResponse<T> Ok(
        T data,
        PaginationMeta meta,
        string? message = null,
        int statusCode = StatusCodes.Status200OK) => new()
    {
        Status = "success",
        StatusCode = statusCode,
        Message = message,
        Data = data,
        Meta = meta
    };

    // Sukses membuat data baru (HTTP 201)
    public static ApiResponse<T> Created(T data, string? message = "Data berhasil dibuat.") =>
        Ok(data, message, StatusCodes.Status201Created);
}