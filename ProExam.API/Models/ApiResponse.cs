using System.Text.Json.Serialization;

namespace ProExam.API.Models;

public class ApiResponse<T>
{
    [JsonPropertyName("success")]
    public bool Success { get; init; }

    [JsonPropertyName("data")]
    public T? Data { get; init; }

    [JsonPropertyName("error")]
    public string? Error { get; init; }

    [JsonPropertyName("correlationId")]
    public string? CorrelationId { get; init; }

    public static ApiResponse<T> Ok(T data, string? correlationId = null) =>
        new() { Success = true, Data = data, CorrelationId = correlationId };

    public static ApiResponse<T> Fail(string error, string? correlationId = null) =>
        new() { Success = false, Error = error, CorrelationId = correlationId };
}
