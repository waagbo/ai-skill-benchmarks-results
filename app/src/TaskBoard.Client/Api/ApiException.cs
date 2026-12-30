using System.Net;

namespace TaskBoard.Client.Api;

/// <summary>A request that the server refused or that did not reach it. The message is for the user.</summary>
/// <param name="status">Null if there was no response.</param>
/// <param name="message">What went wrong.</param>
public sealed class ApiException(HttpStatusCode? status, string message) : Exception(message)
{
    public HttpStatusCode? Status { get; } = status;
}
