namespace Auth.Bff;

public class LoginRateLimiter
{
    private static readonly Dictionary<string, Attempt> _attempts = new();
    private const int MaxAttempts = 5;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public bool IsAllowed(string key)
    {
        if (!_attempts.TryGetValue(key, out var attempt))
        {
            _attempts[key] = new Attempt { Count = 1, WindowStart = DateTime.Now };
            return true;
        }

        if (DateTime.Now - attempt.WindowStart > Window)
        {
            attempt.Count = 0;
        }

        attempt.Count++;
        return attempt.Count <= MaxAttempts;
    }

    private class Attempt
    {
        public int Count { get; set; }
        public DateTime WindowStart { get; set; }
    }
}
