using System.Text.Json;
using GroupRide.Api.Dtos;
using GroupRide.Api.Hubs;
using GroupRide.Cohesion;
using GroupRide.Domain.Entities;
using GroupRide.Domain.Enums;
using GroupRide.Domain.Interfaces;
using GroupRide.Infrastructure.Data;
using Microsoft.AspNetCore.SignalR;

namespace GroupRide.Api.Services;

/// <summary>
/// Evaluates pack cohesion, persists projection/alert updates, and broadcasts PackCohesionUpdated.
/// </summary>
public sealed class CohesionBroadcastHelper
{
    private readonly RouteProjector _projector;
    private readonly PackCohesionEvaluator _evaluator;
    private readonly CohesionStateTracker _tracker;
    private readonly IMapProvider _maps;
    private readonly IPushSender _push;
    private readonly IHubContext<RideHub> _hub;

    public CohesionBroadcastHelper(
        RouteProjector projector,
        PackCohesionEvaluator evaluator,
        CohesionStateTracker tracker,
        IMapProvider maps,
        IPushSender push,
        IHubContext<RideHub> hub)
    {
        _projector = projector;
        _evaluator = evaluator;
        _tracker = tracker;
        _maps = maps;
        _push = push;
        _hub = hub;
    }

    public async Task<PackCohesionSnapshot> EvaluateAndBroadcastAsync(
        AppDbContext db,
        Ride ride,
        bool persistDb = true,
        CancellationToken ct = default)
    {
        var activeMembers = ride.Members
            .Where(m => m.LeftAt is null && m.LastLat is not null && m.LastLng is not null)
            .ToList();

        var positions = activeMembers
            .Select(m => new RiderPosition(
                m.UserId,
                m.User.DisplayName,
                m.Role,
                m.Status,
                m.LastLat!.Value,
                m.LastLng!.Value,
                m.LastSpeedMps,
                m.LastLocationAt ?? DateTime.UtcNow,
                m.Status == RiderStatus.Paused,
                m.DistanceSinceStartKm,
                m.MovingTimeSeconds))
            .ToList();

        var route = _projector.ParsePolyline(ride.RoutePolyline);
        var thresholds = new CohesionThresholds(
            ride.WarningThresholdMeters,
            ride.SplitThresholdMeters,
            ride.SplitDurationSeconds,
            ride.OffRouteThresholdMeters,
            ride.OffRouteDurationSeconds,
            ride.StaleThresholdSeconds,
            ride.OfflineThresholdSeconds);

        var snapshot = _evaluator.Evaluate(ride.Id, positions, route, thresholds, _tracker);

        // Store latest projection values on members
        foreach (var s in snapshot.Riders)
        {
            var m = activeMembers.FirstOrDefault(x => x.UserId == s.UserId);
            if (m is not null)
            {
                m.LastAlongRouteMeters = s.AlongRouteMeters;
                m.LastLateralOffRouteMeters = s.LateralOffRouteMeters;
            }
        }

        var (becameSplit, becameJoined, shouldSuggestRegroup) = _tracker.UpdateFromSnapshot(snapshot);
        var newlyOffline = _tracker.DetectNewlyOfflineRiders(ride.Id, snapshot.Riders);
        var allMemberIds = ride.Members.Where(m => m.LeftAt is null).Select(m => m.UserId).ToList();

        if (becameSplit)
        {
            var separated = snapshot.Riders.Where(r => r.IsSeparated && r.Freshness != RiderFreshness.Offline).ToList();
            var alert = CreateAlert(
                ride.Id, AlertType.Split, snapshot.Summary, allMemberIds,
                JsonSerializer.Serialize(new { Count = separated.Count, Riders = separated }));
            db.Alerts.Add(alert);
            if (persistDb) await db.SaveChangesAsync(ct);

            await _hub.Clients.Group(GroupName(ride.Id)).SendAsync("AlertRaised", ToAlertDto(alert), ct);
            await _push.SendToUsersAsync(allMemberIds, "Group split", snapshot.Summary);
        }

        foreach (var off in newlyOffline)
        {
            var msg = $"{off.DisplayName} lost contact (last known location pinned).";
            var alert = CreateAlert(
                ride.Id, AlertType.ContactLost, msg, allMemberIds,
                JsonSerializer.Serialize(new { off.UserId, off.Lat, off.Lng, off.SecondsSinceLastContact }),
                off.UserId);
            db.Alerts.Add(alert);
            if (persistDb) await db.SaveChangesAsync(ct);

            await _hub.Clients.Group(GroupName(ride.Id)).SendAsync("AlertRaised", ToAlertDto(alert), ct);
        }

        if (becameJoined)
        {
            var alert = CreateAlert(ride.Id, AlertType.Rejoined, "Group has regrouped.", allMemberIds);
            db.Alerts.Add(alert);
            if (persistDb) await db.SaveChangesAsync(ct);

            await _hub.Clients.Group(GroupName(ride.Id)).SendAsync("AlertRaised", ToAlertDto(alert), ct);
        }

        if (shouldSuggestRegroup && snapshot.Level == CohesionLevel.Red && positions.Count > 0)
        {
            var lead = positions.FirstOrDefault(p => p.Role == RideRole.Leader) ?? positions[0];
            var pois = await _maps.FindRegroupPointsNearAsync(lead.Lat, lead.Lng, 15_000, ct);
            var best = pois.FirstOrDefault() ?? new RegroupPointCandidate("Pull over safely", "rest", lead.Lat, lead.Lng, 0);
            var distKm = best.DistanceMeters / 1000.0;
            var msg = $"Regroup recommended in {distKm:0.0} km at {best.Name}";

            var recipients = ride.Members
                .Where(m => m.LeftAt is null && m.Role is RideRole.Leader or RideRole.Sweep)
                .Select(m => m.UserId)
                .DefaultIfEmpty(lead.UserId)
                .ToList();

            var alert = CreateAlert(ride.Id, AlertType.Regroup, msg, recipients, JsonSerializer.Serialize(best));
            db.Alerts.Add(alert);
            if (persistDb) await db.SaveChangesAsync(ct);
            _tracker.MarkRegroupSuggested(ride.Id);

            await _hub.Clients.Group(GroupName(ride.Id)).SendAsync("RegroupSuggested", new { Message = msg, Point = best }, ct);
            await _hub.Clients.Group(GroupName(ride.Id)).SendAsync("AlertRaised", ToAlertDto(alert), ct);
        }

        if (persistDb) await db.SaveChangesAsync(ct);

        await _hub.Clients.Group(GroupName(ride.Id)).SendAsync("PackCohesionUpdated", ToDto(snapshot), ct);
        return snapshot;
    }

    public static PackCohesionDto ToDto(PackCohesionSnapshot s) => new(
        s.RideId,
        s.Level.ToString(),
        s.PackStartMeters,
        s.PackEndMeters,
        s.PackSpreadMeters,
        s.PackSpanPolyline.Select(p => new GeoPointDto(p.Lat, p.Lng)).ToList(),
        s.Summary,
        s.EvaluatedAt,
        s.Riders.Select(r => new RiderCohesionStatusDto(
            r.UserId,
            r.DisplayName,
            r.Role.ToString(),
            r.Status.ToString(),
            r.Lat,
            r.Lng,
            r.AlongRouteMeters,
            r.LateralOffRouteMeters,
            r.Freshness.ToString(),
            r.SecondsSinceLastContact,
            r.IsOffRoute,
            r.IsSeparated,
            r.SeparationReason,
            r.DistanceCompletedKm,
            r.MovingTimeSeconds)).ToList());

    private static string GroupName(Guid rideId) => $"ride:{rideId}";

    private static Alert CreateAlert(
        Guid rideId,
        AlertType type,
        string message,
        IEnumerable<Guid> recipients,
        string? payloadJson = null,
        Guid? relatedUserId = null) =>
        new()
        {
            RideId = rideId,
            Type = type,
            Message = message,
            PayloadJson = payloadJson,
            RelatedUserId = relatedUserId,
            RecipientsJson = JsonSerializer.Serialize(recipients.Distinct())
        };

    private static AlertDto ToAlertDto(Alert a) =>
        new(a.Id, a.Type.ToString(), a.Message, a.PayloadJson, a.RelatedUserId, a.CreatedAt, a.RecipientsJson);
}
