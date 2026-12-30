namespace TaskBoard.Web.Features.Auth;

/// <summary>
/// Limits how often one client address can fail to sign in. An attempt counts from the moment it starts,
/// so that parallel guesses cannot slip past, and is taken back if it succeeds.
/// </summary>
public sealed class FailedSignInLimiter(TimeProvider time)
{
    private const int Limit = 20;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(5);

    private readonly Dictionary<string, List<DateTimeOffset>> _attempts = [];
    private readonly Lock _lock = new();

    public bool TryStart(string address, out DateTimeOffset attempt)
    {
        lock (_lock)
        {
            attempt = time.GetUtcNow();
            var oldest = attempt - Window;
            foreach (var (key, stamps) in _attempts.ToList())
            {
                stamps.RemoveAll(stamp => stamp <= oldest);
                if (stamps.Count == 0)
                {
                    _attempts.Remove(key);
                }
            }

            if (!_attempts.TryGetValue(address, out var recent))
            {
                _attempts[address] = recent = [];
            }

            if (recent.Count >= Limit)
            {
                return false;
            }

            recent.Add(attempt);
            return true;
        }
    }

    public void Succeeded(string address, DateTimeOffset attempt)
    {
        lock (_lock)
        {
            if (_attempts.TryGetValue(address, out var recent))
            {
                recent.Remove(attempt);
            }
        }
    }
}
