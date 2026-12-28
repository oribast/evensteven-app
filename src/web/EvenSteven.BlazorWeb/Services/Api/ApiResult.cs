using EvenSteven.Shared.Errors;

namespace EvenSteven.BlazorWeb.Services.Api;

public sealed record ApiResult<TResponse>(
    bool IsSuccess,
    TResponse? Value,
    int? StatusCode,
    string? Title,
    string? Detail,
    string? Code,
    IReadOnlyList<ValidationError>? Errors,
    bool IsNetworkError
);

public static class ApiResult
{
    public static ApiResult<TResponse> Ok<TResponse>(TResponse value, int statusCode) =>
        new(true, value, statusCode, null, null, null, null, false);

    public static ApiResult<TResponse> Failure<TResponse>(
        int statusCode,
        string? title = null,
        string? detail = null,
        string? code = null,
        IReadOnlyList<ValidationError>? errors = null) =>
        new(false, default, statusCode, title, detail, code, errors, false);

    public static ApiResult<TResponse> NetworkError<TResponse>() =>
        new(false, default, null, null, null, null, null, true);
}
