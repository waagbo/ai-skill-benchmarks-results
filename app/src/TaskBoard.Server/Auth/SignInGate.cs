namespace TaskBoard.Server.Auth;

/// <summary>
/// Attempts to sign in as one user take turns. Identity reads the count of failures and writes it
/// back, so guesses sent at the same time would otherwise count as one and get round the lockout.
/// Holds for one server process; with several, the turns belong in the database.
/// </summary>
public sealed class SignInGate
{
    private readonly SemaphoreSlim[] _turns = [.. Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1))];

    public async Task<IDisposable> EnterAsync(string email, CancellationToken cancel)
    {
        var turn = _turns[(uint)StringComparer.OrdinalIgnoreCase.GetHashCode(email) % _turns.Length];
        await turn.WaitAsync(cancel);
        return new Turn(turn);
    }

    private sealed class Turn(SemaphoreSlim turn) : IDisposable
    {
        public void Dispose() => turn.Release();
    }
}
