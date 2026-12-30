using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Services;

public sealed class ApiException(HttpStatusCode statusCode, string message) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}

public static class ApiError
{
    public static async Task ThrowIfFailure(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var message = $"The request failed ({(int)response.StatusCode}).";
        try
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
            if (!string.IsNullOrWhiteSpace(error?.Message))
            {
                message = error.Message;
            }
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            // Use the status message when the server did not return JSON.
        }

        throw new ApiException(response.StatusCode, message);
    }
}
