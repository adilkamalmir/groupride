using GroupRide.Domain.Enums;

namespace GroupRide.Cohesion;

/// <summary>
/// Evaluates real-time pack cohesion along a planned route corridor (with unplanned-ride fallback),
/// including Green/Yellow/Red span calculation, off-route deviation, and cellular staleness.
/// </summary>
public class PackCohesionEvaluator
{
    private readonly RouteProjector _projector;
    private readonly SplitDetector _fallbackDetector;

    public PackCohesionEvaluator(RouteProjector? projector = null, SplitDetector? fallbackDetector = null)
    {
        _projector = projector ?? new RouteProjector();
        _fallbackDetector = fallbackDetector ?? new SplitDetector();
    }

    public PackCohesionSnapshot Evaluate(
        Guid rideId,
        IReadOnlyList<RiderPosition> riders,
        IReadOnlyList<GeoPoint> route,
        CohesionThresholds thresholds,
        CohesionStateTracker tracker,
        DateTime? utcNow = null)
    {
        var now = utcNow ?? DateTime.UtcNow;

        if (riders.Count < 2)
        {
            var soloStatuses = riders.Select(r =>
            {
                var proj = route.Count >= 2 ? _projector.Project(route, r.Lat, r.Lng) : (RouteProjection?)null;
                var age = Math.Max(0, (int)(now - r.Timestamp.ToUniversalTime()).TotalSeconds);
                var freshness = ClassifyFreshness(age, thresholds);
                return new RiderCohesionStatus(
                    r.UserId, r.DisplayName, r.Role, r.Status,
                    r.Lat, r.Lng,
                    proj?.AlongRouteMeters, proj?.LateralOffRouteMeters,
                    freshness, age,
                    false, false, null,
                    r.DistanceCompletedKm, r.MovingTimeSeconds);
            }).ToList();

            var waitingSummary = riders.Count == 0 ? "No active riders." : "Waiting for more riders to join.";
            return new PackCohesionSnapshot(
                rideId, CohesionLevel.Waiting, null, null, 0,
                Array.Empty<GeoPoint>(), waitingSummary, now, soloStatuses);
        }

        var hasRoute = route.Count >= 2;
        var projections = new Dictionary<Guid, RouteProjection>();
        var freshnessMap = new Dictionary<Guid, (RiderFreshness Freshness, int AgeSeconds)>();

        foreach (var r in riders)
        {
            var age = Math.Max(0, (int)(now - r.Timestamp.ToUniversalTime()).TotalSeconds);
            freshnessMap[r.UserId] = (ClassifyFreshness(age, thresholds), age);
            if (hasRoute)
                projections[r.UserId] = _projector.Project(route, r.Lat, r.Lng);
        }

        double? packStartMeters = null;
        double? packEndMeters = null;
        double packSpreadMeters = 0;
        IReadOnlyList<GeoPoint> spanPolyline = Array.Empty<GeoPoint>();

        var rawBehindFlags = new Dictionary<Guid, bool>();
        var rawOffRouteFlags = new Dictionary<Guid, bool>();

        if (hasRoute)
        {
            var onRouteLiveOrStale = riders
                .Where(r => freshnessMap[r.UserId].Freshness != RiderFreshness.Offline &&
                            projections[r.UserId].LateralOffRouteMeters <= thresholds.OffRouteMeters)
                .ToList();

            var anchorPool = onRouteLiveOrStale.Count > 0 ? onRouteLiveOrStale : riders.ToList();
            var anchorAlong = anchorPool
                .Select(r => projections[r.UserId].AlongRouteMeters)
                .OrderBy(x => x)
                .ToList();

            // Reference pack front/back using median/leader cluster so a single outlier doesn't skew span
            var medianAlong = anchorAlong[anchorAlong.Count / 2];
            var healthyCluster = anchorPool
                .Where(r => Math.Abs(projections[r.UserId].AlongRouteMeters - medianAlong) <= thresholds.SplitMeters)
                .ToList();
            if (healthyCluster.Count == 0)
                healthyCluster = anchorPool;

            packStartMeters = healthyCluster.Min(r => projections[r.UserId].AlongRouteMeters);
            packEndMeters = healthyCluster.Max(r => projections[r.UserId].AlongRouteMeters);
            packSpreadMeters = riders.Max(r => projections[r.UserId].AlongRouteMeters) -
                               riders.Min(r => projections[r.UserId].AlongRouteMeters);

            spanPolyline = _projector.Slice(route, packStartMeters.Value, packEndMeters.Value);

            foreach (var r in riders)
            {
                var proj = projections[r.UserId];
                var gapToPack = Math.Max(0,
                    Math.Max(packStartMeters.Value - proj.AlongRouteMeters,
                             proj.AlongRouteMeters - packEndMeters.Value));
                rawBehindFlags[r.UserId] = gapToPack > thresholds.SplitMeters;
                rawOffRouteFlags[r.UserId] = proj.LateralOffRouteMeters > thresholds.OffRouteMeters;
            }
        }
        else
        {
            var fallback = _fallbackDetector.Evaluate(riders, 300, thresholds.SplitMeters);
            var splitIds = fallback.SplitRiders.Select(s => s.UserId).ToHashSet();
            for (var i = 0; i < riders.Count; i++)
            {
                for (var j = i + 1; j < riders.Count; j++)
                {
                    var d = GeoMath.HaversineMeters(riders[i].Lat, riders[i].Lng, riders[j].Lat, riders[j].Lng);
                    if (d > packSpreadMeters) packSpreadMeters = d;
                }
            }
            foreach (var r in riders)
            {
                rawBehindFlags[r.UserId] = splitIds.Contains(r.UserId);
                rawOffRouteFlags[r.UserId] = false;
            }
        }

        // Apply debounce tracking per rider
        var statuses = new List<RiderCohesionStatus>(riders.Count);
        foreach (var r in riders)
        {
            var (freshness, age) = freshnessMap[r.UserId];
            var (debouncedBehind, debouncedOffRoute) = tracker.EvaluateRiderDebounce(
                rideId,
                r.UserId,
                rawBehindFlags[r.UserId],
                rawOffRouteFlags[r.UserId],
                thresholds.SplitDurationSeconds,
                thresholds.OffRouteDurationSeconds,
                now);

            var isOffline = freshness == RiderFreshness.Offline;
            var isSeparated = debouncedBehind || debouncedOffRoute || isOffline;
            string? reason = isOffline
                ? "offline"
                : debouncedOffRoute
                    ? "off_route"
                    : debouncedBehind
                        ? "behind"
                        : null;

            projections.TryGetValue(r.UserId, out var proj);
            statuses.Add(new RiderCohesionStatus(
                r.UserId,
                r.DisplayName,
                r.Role,
                r.Status,
                r.Lat,
                r.Lng,
                hasRoute ? proj.AlongRouteMeters : null,
                hasRoute ? proj.LateralOffRouteMeters : null,
                freshness,
                age,
                debouncedOffRoute,
                isSeparated,
                reason,
                r.DistanceCompletedKm,
                r.MovingTimeSeconds));
        }

        var anySeparated = statuses.Any(s => s.IsSeparated);
        var anyStale = statuses.Any(s => s.Freshness == RiderFreshness.Stale);
        var anyRawOffRoute = rawOffRouteFlags.Values.Any(v => v);

        var level = anySeparated
            ? CohesionLevel.Red
            : (anyStale || anyRawOffRoute || packSpreadMeters > thresholds.WarningMeters)
                ? CohesionLevel.Yellow
                : CohesionLevel.Green;

        var summary = BuildSummary(level, statuses, packSpreadMeters);

        return new PackCohesionSnapshot(
            rideId,
            level,
            packStartMeters,
            packEndMeters,
            packSpreadMeters,
            spanPolyline,
            summary,
            now,
            statuses);
    }

    private static RiderFreshness ClassifyFreshness(int ageSeconds, CohesionThresholds t)
    {
        if (ageSeconds > t.OfflineSeconds) return RiderFreshness.Offline;
        if (ageSeconds > t.StaleSeconds) return RiderFreshness.Stale;
        return RiderFreshness.Live;
    }

    private static string BuildSummary(
        CohesionLevel level,
        IReadOnlyList<RiderCohesionStatus> statuses,
        double spreadMeters)
    {
        if (level == CohesionLevel.Green)
            return "Group is together.";

        var offline = statuses.Where(s => s.Freshness == RiderFreshness.Offline).ToList();
        if (offline.Count > 0)
            return $"{offline[0].DisplayName} lost contact.";

        var offRoute = statuses.Where(s => s.IsOffRoute).ToList();
        if (offRoute.Count > 0)
            return $"{offRoute[0].DisplayName} is off route.";

        var behind = statuses.Where(s => s.IsSeparated).ToList();
        if (behind.Count > 0)
            return $"{behind.Count} rider{(behind.Count == 1 ? "" : "s")} separated.";

        var stale = statuses.Where(s => s.Freshness == RiderFreshness.Stale).ToList();
        if (stale.Count > 0)
            return $"{stale[0].DisplayName} signal is stale.";

        return $"Pack stretched ({spreadMeters:0}m).";
    }
}
