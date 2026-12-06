using System.Collections.Concurrent;

namespace GroupRide.Api.Services;

/// <summary>
/// Enforces a 30-second per-recipient cooldown for one-tap peer waves.
/// </summary>
public sealed class WaveCooldownTracker
{
    private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(30);
    private readonly ConcurrentDictionary<(Guid RideId, Guid SenderId, Guid TargetId), DateTime> _lastSent = new();

    public (bool Accepted, int CooldownRemainingSeconds) TrySend(
        Guid rideId,
        Guid senderId,
        Guid targetId,
        DateTime? utcNow = null)
    {
        var now = utcNow ?? DateTime.UtcNow;
        var key = (rideId, senderId, targetId);

        if (_lastSent.TryGetValue(key, out var prev))
        {
            var elapsed = now - prev;
            if (elapsed < Cooldown)
            {
                var remaining = Math.Max(1, (int)Math.Ceiling((Cooldown - elapsed).TotalSeconds));
                return (false, remaining);
            }
        }

        _lastSent[key] = now;
        return (true, 0);
    }

    public void ClearRide(Guid rideId)
    {
        foreach (var key in _lastSent.Keys.Where(k => k.RideId == rideId).ToList())
            _lastSent.TryRemove(key, out _);
    }
}
