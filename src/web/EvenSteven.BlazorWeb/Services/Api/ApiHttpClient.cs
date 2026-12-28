using System.Net.Http.Json;
using System.Text.Json;

using EvenSteven.Shared.Errors;

namespace EvenSteven.BlazorWeb.Services.Api;

public class ApiHttpClient(HttpClient httpClient)
{
    private sealed record ApiProblemResponse(string? Title, string? Detail, string? Code, IReadOnlyList<ValidationError>? Errors);

    public async Task<ApiResult<TResponse>> PostAsync<TRequest, TResponse>(string path,
        TRequest request, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response;
        try
        {
            response = await httpClient.PostAsJsonAsync(path, request, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return ApiResult.NetworkError<TResponse>();
        }

        using (response)
        {
            if (response.IsSuccessStatusCode)
            {
                var value = await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken);

                return value is not null
                    ? ApiResult.Ok(value, (int)response.StatusCode)
                    : ApiResult.Failure<TResponse>((int)response.StatusCode, title: "Пустой ответ сервера");
            }

            try
            {
                var statusCode = (int)response.StatusCode;
                var problem = await response.Content.ReadFromJsonAsync<ApiProblemResponse>(cancellationToken);

                return problem is not null
                    ? ApiResult.Failure<TResponse>(statusCode, problem.Title, problem.Detail, problem.Code, problem.Errors)
                    : ApiResult.Failure<TResponse>(statusCode);
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException)
            {
                return ApiResult.Failure<TResponse>((int)response.StatusCode);
            }
        }   
    }
}
