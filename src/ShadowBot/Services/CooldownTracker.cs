namespace ShadowBot.Services;

/// <summary>Tracks per-user, per-command cooldowns in memory.</summary>
public sealed class CooldownTracker(TimeProvider timeProvider)
{
    private const int PruneThreshold = 1_000;
    private readonly Dictionary<(ulong UserId, string Command), DateTimeOffset> _expiries = [];
    private readonly Lock _gate = new();

    /// <summary>
    /// Starts a cooldown and returns true if the user is free to run the command.
    /// Returns false, with the time left in <paramref name="retryAfter"/>, if they are still cooling down.
    /// </summary>
    public bool TryAcquire(ulong userId, string command, TimeSpan cooldown, out TimeSpan retryAfter)
    {
        retryAfter = TimeSpan.Zero;
        if (cooldown <= TimeSpan.Zero)
        {
            return true;
        }

        var now = timeProvider.GetUtcNow();
        var key = (userId, command);
        lock (_gate)
        {
            if (_expiries.TryGetValue(key, out var until) && until > now)
            {
                retryAfter = until - now;
                return false;
            }

            _expiries[key] = now + cooldown;
            if (_expiries.Count > PruneThreshold)
            {
                foreach (var expired in _expiries.Where(e => e.Value <= now).Select(e => e.Key).ToList())
                {
                    _expiries.Remove(expired);
                }
            }

            return true;
        }
    }
}
