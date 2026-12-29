using Microsoft.Extensions.Caching.Memory;
using QuranSchool.Application.Abstractions.Authentication;

namespace QuranSchool.Infrastructure.Authentication;

/// <summary>
/// Counts wrong passwords in memory, so it needs one running backend. Everyone at the school can share one address:
/// a wrong password of one person must not stop the others, and guessing from elsewhere must not easily stop the real user.
/// </summary>
public sealed class LoginAttempts : ILoginAttempts, IDisposable
{
    public const int MaxPerUserAndAddress = 5;
    public const int MaxPerUser = 50;
    public const int MaxPerAddress = 200;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    private readonly MemoryCache _counters = new(new MemoryCacheOptions());
    private readonly Lock _lock = new();

    public bool TryStart(string username, string address)
    {
        username = Normalize(username);
        lock (_lock)
        {
            var both = Get((username, address));
            var user = Get((username, string.Empty));
            var place = Get((string.Empty, address));
            if (both.Count >= MaxPerUserAndAddress || user.Count >= MaxPerUser || place.Count >= MaxPerAddress)
            {
                return false;
            }

            // Counted before the password is checked, so tries at the same moment count too.
            both.Count++;
            user.Count++;
            place.Count++;
            return true;
        }
    }

    public void Succeed(string username, string address)
    {
        username = Normalize(username);
        lock (_lock)
        {
            _counters.Remove((username, address));
            var user = Get((username, string.Empty));
            var place = Get((string.Empty, address));
            user.Count = Math.Max(0, user.Count - 1);
            place.Count = Math.Max(0, place.Count - 1);
        }
    }

    public void Dispose() => _counters.Dispose();

    private Counter Get((string Username, string Address) key) =>
        _counters.GetOrCreate(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = Window;
            return new Counter();
        })!;

    private static string Normalize(string username) => username.Trim().ToUpperInvariant();

    private sealed class Counter
    {
        public int Count { get; set; }
    }
}
