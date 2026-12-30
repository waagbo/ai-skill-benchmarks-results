namespace TaskBoard.Client.Services;

public enum ApiStatus
{
    Ok,
    SignedOut,
    NotFound,

    /// <summary>The server said no, and the message says why.</summary>
    Refused,

    /// <summary>The server said no because the data is no longer what the request took it to be.</summary>
    Conflict,

    /// <summary>The server or the way to it failed. Trying again may work.</summary>
    Failed,
}

public record ApiResult(ApiStatus Status, string? Message = null)
{
    public bool IsOk => Status == ApiStatus.Ok;
}

public sealed record ApiResult<T>(ApiStatus Status, T? Value = default, string? Message = null) : ApiResult(Status, Message);
