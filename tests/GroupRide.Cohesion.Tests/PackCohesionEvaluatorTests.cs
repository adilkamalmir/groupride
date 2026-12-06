using GroupRide.Api.Services;
using GroupRide.Cohesion;
using GroupRide.Domain.Enums;
using Xunit;

namespace GroupRide.Cohesion.Tests;

public class PackCohesionEvaluatorTests
{
    private readonly PackCohesionEvaluator _evaluator = new();
    private readonly List<GeoPoint> _route =
    [
        new(45.4000, -75.7000),
        new(45.4200, -75.7000) // ~2.22 km north
    ];

    private static RiderPosition Rider(Guid id, string name, RideRole role, double lat, double lng, DateTime ts) =>
        new(id, name, role, RiderStatus.Riding, lat, lng, 15, ts);

    [Fact]
    public void SingleRider_ReturnsWaiting()
    {
        var tracker = new CohesionStateTracker();
        var now = DateTime.UtcNow;
        var snap = _evaluator.Evaluate(
            Guid.NewGuid(),
            [Rider(Guid.NewGuid(), "Lead", RideRole.Leader, 45.405, -75.700, now)],
            _route,
            new CohesionThresholds(),
            tracker,
            now);

        Assert.Equal(CohesionLevel.Waiting, snap.Level);
    }

    [Fact]
    public void HealthyPack_Within250m_ReturnsGreenAndRibbon()
    {
        var tracker = new CohesionStateTracker();
        var now = DateTime.UtcNow;
        var snap = _evaluator.Evaluate(
            Guid.NewGuid(),
            [
                Rider(Guid.NewGuid(), "Lead", RideRole.Leader, 45.4060, -75.7000, now),
                Rider(Guid.NewGuid(), "Mia", RideRole.Rider, 45.4050, -75.7000, now),
            ],
            _route,
            new CohesionThresholds(),
            tracker,
            now);

        Assert.Equal(CohesionLevel.Green, snap.Level);
        Assert.True(snap.PackSpanPolyline.Count >= 2);
        Assert.All(snap.Riders, r => Assert.False(r.IsSeparated));
    }

    [Fact]
    public void StretchedPack_Between250And500m_ReturnsYellow()
    {
        var tracker = new CohesionStateTracker();
        var now = DateTime.UtcNow;
        // ~333m apart along route
        var snap = _evaluator.Evaluate(
            Guid.NewGuid(),
            [
                Rider(Guid.NewGuid(), "Lead", RideRole.Leader, 45.4080, -75.7000, now),
                Rider(Guid.NewGuid(), "Mia", RideRole.Rider, 45.4050, -75.7000, now),
            ],
            _route,
            new CohesionThresholds(),
            tracker,
            now);

        Assert.Equal(CohesionLevel.Yellow, snap.Level);
    }

    [Fact]
    public void SplitOver500m_Debounced45s_TurnsRedAfterDuration()
    {
        var tracker = new CohesionStateTracker();
        var rideId = Guid.NewGuid();
        var t0 = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
        var lead = Guid.NewGuid();
        var sweep = Guid.NewGuid();
        var mid = Guid.NewGuid();

        List<RiderPosition> Positions(DateTime t) =>
        [
            Rider(lead, "Lead", RideRole.Leader, 45.4120, -75.7000, t),
            Rider(mid, "Mid", RideRole.Rider, 45.4115, -75.7000, t),
            Rider(sweep, "Sweep", RideRole.Sweep, 45.4050, -75.7000, t), // ~770m behind pack
        ];

        // At t0: not yet 45s -> not Red separated
        var s0 = _evaluator.Evaluate(rideId, Positions(t0), _route, new CohesionThresholds(), tracker, t0);
        Assert.NotEqual(CohesionLevel.Red, s0.Level);

        // At t0 + 46s: debounced -> Red + sweep separated ("behind")
        var t1 = t0.AddSeconds(46);
        var s1 = _evaluator.Evaluate(rideId, Positions(t1), _route, new CohesionThresholds(), tracker, t1);
        Assert.Equal(CohesionLevel.Red, s1.Level);
        var sweepStatus = s1.Riders.Single(r => r.UserId == sweep);
        Assert.True(sweepStatus.IsSeparated);
        Assert.Equal("behind", sweepStatus.SeparationReason);
    }

    [Fact]
    public void StaleAndOfflineRiders_TransitionYellowThenRedAndEmitContactLostOnce()
    {
        var tracker = new CohesionStateTracker();
        var rideId = Guid.NewGuid();
        var now = new DateTime(2026, 12, 6, 12, 5, 0, DateTimeKind.Utc);
        var lead = Guid.NewGuid();
        var mia = Guid.NewGuid();

        // Mia stale at 35s -> Yellow
        var staleSnap = _evaluator.Evaluate(
            rideId,
            [
                Rider(lead, "Lead", RideRole.Leader, 45.4060, -75.7000, now),
                Rider(mia, "Mia", RideRole.Rider, 45.4055, -75.7000, now.AddSeconds(-35)),
            ],
            _route,
            new CohesionThresholds(),
            tracker,
            now);
        Assert.Equal(CohesionLevel.Yellow, staleSnap.Level);
        Assert.Equal(RiderFreshness.Stale, staleSnap.Riders.Single(r => r.UserId == mia).Freshness);

        // Mia offline at 65s -> Red + newly offline detected once
        var offlineSnap = _evaluator.Evaluate(
            rideId,
            [
                Rider(lead, "Lead", RideRole.Leader, 45.4060, -75.7000, now),
                Rider(mia, "Mia", RideRole.Rider, 45.4055, -75.7000, now.AddSeconds(-65)),
            ],
            _route,
            new CohesionThresholds(),
            tracker,
            now);
        Assert.Equal(CohesionLevel.Red, offlineSnap.Level);
        Assert.Equal("offline", offlineSnap.Riders.Single(r => r.UserId == mia).SeparationReason);
        Assert.Single(tracker.DetectNewlyOfflineRiders(rideId, offlineSnap.Riders));
        Assert.Empty(tracker.DetectNewlyOfflineRiders(rideId, offlineSnap.Riders));
    }

    [Fact]
    public void UnplannedRideWithoutRoute_FallsBackToInterRiderDistance()
    {
        var tracker = new CohesionStateTracker();
        var now = DateTime.UtcNow;
        var snap = _evaluator.Evaluate(
            Guid.NewGuid(),
            [
                Rider(Guid.NewGuid(), "Lead", RideRole.Leader, 45.4060, -75.7000, now),
                Rider(Guid.NewGuid(), "Mia", RideRole.Rider, 45.4055, -75.7000, now),
            ],
            Array.Empty<GeoPoint>(),
            new CohesionThresholds(),
            tracker,
            now);

        Assert.Equal(CohesionLevel.Green, snap.Level);
        Assert.Empty(snap.PackSpanPolyline);
    }

    [Fact]
    public void OffRouteOver150m_Debounced30s_TurnsRedAfterDuration()
    {
        var tracker = new CohesionStateTracker();
        var rideId = Guid.NewGuid();
        var t0 = new DateTime(2026, 12, 6, 12, 10, 0, DateTimeKind.Utc);
        var lead = Guid.NewGuid();
        var mia = Guid.NewGuid();

        // ~195 m east of the north-south route, while <250 m straight-line from Lead
        List<RiderPosition> Positions(DateTime t) =>
        [
            Rider(lead, "Lead", RideRole.Leader, 45.4060, -75.7000, t),
            Rider(mia, "Mia", RideRole.Rider, 45.4060, -75.6975, t),
        ];

        var s0 = _evaluator.Evaluate(rideId, Positions(t0), _route, new CohesionThresholds(), tracker, t0);
        Assert.NotEqual(CohesionLevel.Red, s0.Level);
        Assert.False(s0.Riders.Single(r => r.UserId == mia).IsOffRoute);

        var t20 = t0.AddSeconds(20);
        var s1 = _evaluator.Evaluate(rideId, Positions(t20), _route, new CohesionThresholds(), tracker, t20);
        Assert.NotEqual(CohesionLevel.Red, s1.Level);
        Assert.False(s1.Riders.Single(r => r.UserId == mia).IsOffRoute);

        var t31 = t0.AddSeconds(31);
        var s2 = _evaluator.Evaluate(rideId, Positions(t31), _route, new CohesionThresholds(), tracker, t31);
        Assert.Equal(CohesionLevel.Red, s2.Level);
        var miaStatus = s2.Riders.Single(r => r.UserId == mia);
        Assert.True(miaStatus.IsOffRoute);
        Assert.True(miaStatus.IsSeparated);
        Assert.Equal("off_route", miaStatus.SeparationReason);
    }

    [Fact]
    public void SplitPack_RejoinsWithin250m_TransitionsRedToGreenAndEmitsBecameJoined()
    {
        var tracker = new CohesionStateTracker();
        var rideId = Guid.NewGuid();
        var t0 = new DateTime(2026, 12, 6, 12, 15, 0, DateTimeKind.Utc);
        var lead = Guid.NewGuid();
        var sweep = Guid.NewGuid();

        List<RiderPosition> SplitPositions(DateTime t) =>
        [
            Rider(lead, "Lead", RideRole.Leader, 45.4120, -75.7000, t),
            Rider(sweep, "Sweep", RideRole.Sweep, 45.4050, -75.7000, t),
        ];

        _evaluator.Evaluate(rideId, SplitPositions(t0), _route, new CohesionThresholds(), tracker, t0);
        var t1 = t0.AddSeconds(46);
        var s1 = _evaluator.Evaluate(rideId, SplitPositions(t1), _route, new CohesionThresholds(), tracker, t1);
        Assert.Equal(CohesionLevel.Red, s1.Level);

        var (becameSplit, becameJoined1, _) = tracker.UpdateFromSnapshot(s1);
        Assert.True(becameSplit);
        Assert.False(becameJoined1);

        var t2 = t0.AddSeconds(60);
        var rejoinedPositions = new List<RiderPosition>
        {
            Rider(lead, "Lead", RideRole.Leader, 45.4120, -75.7000, t2),
            Rider(sweep, "Sweep", RideRole.Sweep, 45.4110, -75.7000, t2),
        };
        var s2 = _evaluator.Evaluate(rideId, rejoinedPositions, _route, new CohesionThresholds(), tracker, t2);
        Assert.Equal(CohesionLevel.Green, s2.Level);

        var (becameSplit2, becameJoined2, _) = tracker.UpdateFromSnapshot(s2);
        Assert.False(becameSplit2);
        Assert.True(becameJoined2);
    }

    [Fact]
    public void WaveCooldownTracker_Enforces30SecondPerRecipientCooldown()
    {
        var tracker = new WaveCooldownTracker();
        var rideId = Guid.NewGuid();
        var sender = Guid.NewGuid();
        var mia = Guid.NewGuid();
        var alex = Guid.NewGuid();
        var t0 = new DateTime(2026, 12, 6, 12, 20, 0, DateTimeKind.Utc);

        var first = tracker.TrySend(rideId, sender, mia, t0);
        Assert.True(first.Accepted);
        Assert.Equal(0, first.CooldownRemainingSeconds);

        var tooSoon = tracker.TrySend(rideId, sender, mia, t0.AddSeconds(10));
        Assert.False(tooSoon.Accepted);
        Assert.Equal(20, tooSoon.CooldownRemainingSeconds);

        var differentTarget = tracker.TrySend(rideId, sender, alex, t0.AddSeconds(10));
        Assert.True(differentTarget.Accepted);
        Assert.Equal(0, differentTarget.CooldownRemainingSeconds);

        var afterCooldown = tracker.TrySend(rideId, sender, mia, t0.AddSeconds(30));
        Assert.True(afterCooldown.Accepted);
        Assert.Equal(0, afterCooldown.CooldownRemainingSeconds);

        tracker.ClearRide(rideId);
        var afterClear = tracker.TrySend(rideId, sender, mia, t0.AddSeconds(31));
        Assert.True(afterClear.Accepted);
        Assert.Equal(0, afterClear.CooldownRemainingSeconds);
    }
}
