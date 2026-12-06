namespace GroupRide.Cohesion;

/// <summary>
/// Tracks per-ride split, off-route, and offline edge transitions so alerts fire only on debounced changes.
/// </summary>
public class CohesionStateTracker
{
    private readonly Dictionary<Guid, RideCohesionState> _states = new();
    private readonly Dictionary<(Guid RideId, Guid UserId), RiderDebounceState> _riderStates = new();
    private readonly Dictionary<Guid, HashSet<Guid>> _offlineAlertedRiders = new();
    private readonly object _lock = new();

    public record RideCohesionState(
        bool IsCurrentlySplit,
        DateTime? SplitSince,
        HashSet<Guid> SplitUserIds,
        bool RegroupSuggested);

    private record RiderDebounceState(DateTime? BehindSince, DateTime? OffRouteSince);

    public (bool DebouncedBehind, bool DebouncedOffRoute) EvaluateRiderDebounce(
        Guid rideId,
        Guid userId,
        bool rawBehind,
        bool rawOffRoute,
        int splitDurationSeconds,
        int offRouteDurationSeconds,
        DateTime nowUtc)
    {
        lock (_lock)
        {
            var key = (rideId, userId);
            _riderStates.TryGetValue(key, out var prev);
            prev ??= new RiderDebounceState(null, null);

            var behindSince = rawBehind ? (prev.BehindSince ?? nowUtc) : (DateTime?)null;
            var offRouteSince = rawOffRoute ? (prev.OffRouteSince ?? nowUtc) : (DateTime?)null;

            _riderStates[key] = new RiderDebounceState(behindSince, offRouteSince);

            var debouncedBehind = behindSince is not null &&
                                  (nowUtc - behindSince.Value).TotalSeconds >= splitDurationSeconds;
            var debouncedOffRoute = offRouteSince is not null &&
                                    (nowUtc - offRouteSince.Value).TotalSeconds >= offRouteDurationSeconds;

            return (debouncedBehind, debouncedOffRoute);
        }
    }

    public IReadOnlyList<RiderCohesionStatus> DetectNewlyOfflineRiders(
        Guid rideId,
        IReadOnlyList<RiderCohesionStatus> statuses)
    {
        lock (_lock)
        {
            if (!_offlineAlertedRiders.TryGetValue(rideId, out var alerted))
            {
                alerted = new HashSet<Guid>();
                _offlineAlertedRiders[rideId] = alerted;
            }

            var newlyOffline = new List<RiderCohesionStatus>();
            foreach (var s in statuses)
            {
                if (s.Freshness == RiderFreshness.Offline)
                {
                    if (alerted.Add(s.UserId))
                        newlyOffline.Add(s);
                }
                else
                {
                    alerted.Remove(s.UserId);
                }
            }
            return newlyOffline;
        }
    }

    public (bool BecameSplit, bool BecameJoined, bool ShouldSuggestRegroup, CohesionResult Result)
        Update(Guid rideId, CohesionResult result, int splitDurationSeconds, DateTime? utcNow = null)
    {
        lock (_lock)
        {
            _states.TryGetValue(rideId, out var prev);
            prev ??= new RideCohesionState(false, null, new HashSet<Guid>(), false);

            var now = utcNow ?? DateTime.UtcNow;
            var becameSplit = false;
            var becameJoined = false;
            var shouldSuggestRegroup = false;

            if (result.IsSplit)
            {
                var splitSince = prev.SplitSince ?? now;
                var durationOk = (now - splitSince).TotalSeconds >= splitDurationSeconds;
                var ids = result.SplitRiders.Select(s => s.UserId).ToHashSet();

                if (!prev.IsCurrentlySplit && durationOk)
                {
                    becameSplit = true;
                    _states[rideId] = prev with
                    {
                        IsCurrentlySplit = true,
                        SplitSince = splitSince,
                        SplitUserIds = ids,
                        RegroupSuggested = false
                    };
                    shouldSuggestRegroup = true;
                }
                else if (!prev.IsCurrentlySplit)
                {
                    _states[rideId] = prev with { SplitSince = splitSince, SplitUserIds = ids };
                }
                else
                {
                    shouldSuggestRegroup = !prev.RegroupSuggested;
                    _states[rideId] = prev with
                    {
                        SplitUserIds = ids,
                        RegroupSuggested = prev.RegroupSuggested || shouldSuggestRegroup
                    };
                }
            }
            else
            {
                if (prev.IsCurrentlySplit)
                    becameJoined = true;

                _states[rideId] = new RideCohesionState(false, null, new HashSet<Guid>(), false);
            }

            return (becameSplit, becameJoined, shouldSuggestRegroup, result);
        }
    }

    public (bool BecameSplit, bool BecameJoined, bool ShouldSuggestRegroup)
        UpdateFromSnapshot(PackCohesionSnapshot snapshot)
    {
        var separated = snapshot.Riders
            .Where(r => r.IsSeparated && r.Freshness != RiderFreshness.Offline)
            .Select(r => new SplitRider(r.UserId, r.DisplayName, r.LateralOffRouteMeters ?? 0))
            .ToList();

        var isSplit = separated.Count > 0;
        var res = new CohesionResult(isSplit, new GeoPoint(0, 0), separated, separated.Count, snapshot.Summary);
        // Debounce already applied per rider in PackCohesionEvaluator, so splitDurationSeconds=0 transitions immediately
        var (becameSplit, becameJoined, shouldRegroup, _) = Update(snapshot.RideId, res, 0, snapshot.EvaluatedAt);
        return (becameSplit, becameJoined, shouldRegroup);
    }

    public void MarkRegroupSuggested(Guid rideId)
    {
        lock (_lock)
        {
            if (_states.TryGetValue(rideId, out var s))
                _states[rideId] = s with { RegroupSuggested = true };
        }
    }

    public void Clear(Guid rideId)
    {
        lock (_lock)
        {
            _states.Remove(rideId);
            _offlineAlertedRiders.Remove(rideId);
            foreach (var k in _riderStates.Keys.Where(k => k.RideId == rideId).ToList())
                _riderStates.Remove(k);
        }
    }
}
