using System.Text.Json;
using GroupRide.Api.Dtos;
using GroupRide.Api.Services;
using GroupRide.Cohesion;
using GroupRide.Domain.Entities;
using GroupRide.Domain.Enums;
using GroupRide.Domain.Interfaces;
using GroupRide.Infrastructure.Data;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace GroupRide.Api.Hubs;

public class RideHub : Hub
{
    private readonly AppDbContext _db;
    private readonly CohesionBroadcastHelper _cohesionHelper;
    private readonly WaveCooldownTracker _waveCooldown;
    private readonly FuelAnalyzer _fuelAnalyzer;
    private readonly IMapProvider _maps;
    private readonly IPushSender _push;
    private readonly ILocationStore _locations;
    private readonly ILogger<RideHub> _logger;

    public RideHub(
        AppDbContext db,
        CohesionBroadcastHelper cohesionHelper,
        WaveCooldownTracker waveCooldown,
        FuelAnalyzer fuelAnalyzer,
        IMapProvider maps,
        IPushSender push,
        ILocationStore locations,
        ILogger<RideHub> logger)
    {
        _db = db;
        _cohesionHelper = cohesionHelper;
        _waveCooldown = waveCooldown;
        _fuelAnalyzer = fuelAnalyzer;
        _maps = maps;
        _push = push;
        _locations = locations;
        _logger = logger;
    }

    public async Task JoinRide(Guid rideId)
    {
        var userId = GetUserId();
        var member = await _db.RideMembers.FirstOrDefaultAsync(m => m.RideId == rideId && m.UserId == userId);
        if (member is null || member.LeftAt is not null)
            throw new HubException("Not an active member of this ride");

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(rideId));
        await Clients.Caller.SendAsync("JoinedRide", rideId);

        var ride = await _db.Rides
            .Include(r => r.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(r => r.Id == rideId);
        if (ride is null) return;

        var activeMembers = ride.Members
            .Where(m => m.LeftAt is null && m.LastLat != null && m.LastLng != null)
            .ToList();
        if (activeMembers.Count > 0)
        {
            var locations = activeMembers.Select(m => new
            {
                m.UserId,
                m.User.DisplayName,
                Role = m.Role.ToString(),
                Status = m.Status.ToString(),
                Lat = m.LastLat,
                Lng = m.LastLng,
                SpeedMps = m.LastSpeedMps,
                Heading = m.LastHeading,
                m.LastLocationAt
            });
            await Clients.Caller.SendAsync("RiderLocationsUpdated", locations);
            await _cohesionHelper.EvaluateAndBroadcastAsync(_db, ride, persistDb: false);
        }
    }

    public async Task LeaveRide(Guid rideId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(rideId));
    }

    public async Task UpdateLocation(Guid rideId, LocationUpdateDto dto)
    {
        var userId = GetUserId();
        var ride = await _db.Rides
            .Include(r => r.Members).ThenInclude(m => m.User).ThenInclude(u => u.Bike)
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.Id == rideId);

        if (ride is null || ride.Status != RideStatus.Live)
            throw new HubException("Ride is not live");

        var member = ride.Members.FirstOrDefault(m => m.UserId == userId && m.LeftAt is null)
                     ?? throw new HubException("Not an active member");

        var ts = dto.Timestamp?.ToUniversalTime() ?? DateTime.UtcNow;
        var prevLat = member.LastLat;
        var prevLng = member.LastLng;
        var prevTs = member.LastLocationAt;

        if (prevLat is not null && prevLng is not null)
        {
            var delta = GeoMath.HaversineMeters(prevLat.Value, prevLng.Value, dto.Lat, dto.Lng) / 1000.0;
            member.DistanceSinceStartKm += delta;
        }

        if (member.Status != RiderStatus.Paused && prevTs is not null && (dto.SpeedMps ?? 0) >= 0.5)
        {
            var dtSec = Math.Clamp((ts - prevTs.Value).TotalSeconds, 0, 60);
            member.MovingTimeSeconds += dtSec;
        }

        member.LastLat = dto.Lat;
        member.LastLng = dto.Lng;
        member.LastSpeedMps = dto.SpeedMps;
        member.LastHeading = dto.Heading;
        member.LastLocationAt = ts;
        member.Attended = true;

        // Auto-stopped if speed near zero for this ping (preserve Paused, Emergency, FuelNeeded)
        if (member.Status is not (RiderStatus.Emergency or RiderStatus.FuelNeeded or RiderStatus.Paused))
        {
            if (dto.SpeedMps is not null && dto.SpeedMps < 0.5)
                member.Status = RiderStatus.Stopped;
            else if (member.Status == RiderStatus.Stopped)
                member.Status = RiderStatus.Riding;
        }

        var pingRecord = new LocationPingRecord(
            rideId, userId, dto.Lat, dto.Lng, dto.SpeedMps, dto.Heading, dto.AccuracyMeters, ts);

        // Hot path: Redis recent window
        await _locations.WriteAsync(pingRecord);

        // Archive to Postgres
        _db.LocationPings.Add(new LocationPing
        {
            RideId = rideId,
            UserId = userId,
            Lat = dto.Lat,
            Lng = dto.Lng,
            SpeedMps = dto.SpeedMps,
            Heading = dto.Heading,
            AccuracyMeters = dto.AccuracyMeters,
            Timestamp = ts
        });

        // Update bike distance for fuel
        var bike = await _db.BikeProfiles.FirstOrDefaultAsync(b => b.UserId == userId);
        if (bike is not null && prevLat is not null && prevLng is not null)
        {
            var delta = GeoMath.HaversineMeters(prevLat.Value, prevLng.Value, dto.Lat, dto.Lng) / 1000.0;
            bike.DistanceSinceFillKm = (bike.DistanceSinceFillKm ?? 0) + delta;
        }

        await _db.SaveChangesAsync();

        var locations = ride.Members
            .Where(m => m.LeftAt is null && m.LastLat is not null)
            .Select(m => new
            {
                m.UserId,
                m.User.DisplayName,
                Role = m.Role.ToString(),
                Status = m.Status.ToString(),
                Lat = m.LastLat,
                Lng = m.LastLng,
                SpeedMps = m.LastSpeedMps,
                Heading = m.LastHeading,
                m.LastLocationAt
            });

        await Clients.Group(GroupName(rideId)).SendAsync("RiderLocationsUpdated", locations);

        // Route-corridor pack cohesion evaluation & broadcast
        await _cohesionHelper.EvaluateAndBroadcastAsync(_db, ride, persistDb: true);

        // Periodic fuel check (cheap): every location update from leader
        if (member.Role == RideRole.Leader)
        {
            var bikes = ride.Members
                .Where(m => m.LeftAt is null && m.User.Bike is not null)
                .Select(m => (
                    m.UserId,
                    m.User.DisplayName,
                    m.User.Bike!.TypicalRangeKm,
                    m.User.Bike.DistanceSinceFillKm ?? 0));
            var estimates = _fuelAnalyzer.Analyze(bikes);
            var fuelMsg = _fuelAnalyzer.BuildAggregateMessage(estimates);
            if (fuelMsg is not null)
            {
                await Clients.Group(GroupName(rideId)).SendAsync("FuelStatus", new
                {
                    Message = fuelMsg,
                    Estimates = estimates
                });
            }
        }
    }

    public async Task SetPaused(Guid rideId, bool isPaused)
    {
        var userId = GetUserId();
        var ride = await _db.Rides
            .Include(r => r.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(r => r.Id == rideId)
            ?? throw new HubException("Ride not found");

        var member = ride.Members.FirstOrDefault(m => m.UserId == userId && m.LeftAt is null)
            ?? throw new HubException("Not an active member");

        if (isPaused)
        {
            member.Status = RiderStatus.Paused;
            member.PausedAt ??= DateTime.UtcNow;
        }
        else
        {
            member.Status = RiderStatus.Riding;
            member.PausedAt = null;
        }

        await _db.SaveChangesAsync();

        await Clients.Group(GroupName(rideId)).SendAsync("RiderStatusChanged", new
        {
            member.UserId,
            member.User.DisplayName,
            Status = member.Status.ToString(),
            IsPaused = isPaused
        });

        await _cohesionHelper.EvaluateAndBroadcastAsync(_db, ride, persistDb: false);
    }

    public async Task<WaveAckDto> SendWave(Guid rideId, Guid targetUserId)
    {
        var userId = GetUserId();
        var members = await _db.RideMembers
            .Include(m => m.User)
            .Where(m => m.RideId == rideId && m.LeftAt == null)
            .ToListAsync();

        var sender = members.FirstOrDefault(m => m.UserId == userId)
            ?? throw new HubException("Not an active member");
        var target = members.FirstOrDefault(m => m.UserId == targetUserId)
            ?? throw new HubException("Target rider is not active in this ride");

        var (accepted, remaining) = _waveCooldown.TrySend(rideId, userId, targetUserId);
        if (!accepted)
            return new WaveAckDto(false, remaining);

        var dto = new WaveReceivedDto(
            rideId,
            userId,
            sender.User.DisplayName,
            targetUserId,
            target.User.DisplayName,
            DateTime.UtcNow);

        await Clients.Group(GroupName(rideId)).SendAsync("WaveReceived", dto);
        return new WaveAckDto(true, 0);
    }

    public async Task SetStatus(Guid rideId, SetStatusRequest req)
    {
        var userId = GetUserId();
        if (!Enum.TryParse<RiderStatus>(req.Status, true, out var status))
            throw new HubException("Invalid status");

        var member = await _db.RideMembers.Include(m => m.User)
            .FirstOrDefaultAsync(m => m.RideId == rideId && m.UserId == userId)
            ?? throw new HubException("Not a member");

        member.Status = status;
        await _db.SaveChangesAsync();

        await Clients.Group(GroupName(rideId)).SendAsync("RiderStatusChanged", new
        {
            member.UserId,
            member.User.DisplayName,
            Status = status.ToString()
        });
    }

    public async Task SendAnnouncement(Guid rideId, AnnouncementRequest req)
    {
        var userId = GetUserId();
        var member = await _db.RideMembers.Include(m => m.User)
            .FirstOrDefaultAsync(m => m.RideId == rideId && m.UserId == userId)
            ?? throw new HubException("Not a member");

        if (member.Role != RideRole.Leader)
            throw new HubException("Only the leader can announce");

        var recipients = await _db.RideMembers.Where(m => m.RideId == rideId).Select(m => m.UserId).ToListAsync();
        var alert = CreateAlert(rideId, AlertType.Announcement, req.Message, recipients, relatedUserId: userId);
        _db.Alerts.Add(alert);
        await _db.SaveChangesAsync();

        await Clients.Group(GroupName(rideId)).SendAsync("AlertRaised", ToAlertDto(alert));
    }

    public async Task RaiseEmergency(Guid rideId, EmergencyRequest req)
    {
        var userId = GetUserId();
        if (!Enum.TryParse<EmergencyType>(req.Type, true, out var type))
            throw new HubException("Invalid emergency type");

        var member = await _db.RideMembers.Include(m => m.User)
            .FirstOrDefaultAsync(m => m.RideId == rideId && m.UserId == userId)
            ?? throw new HubException("Not a member");

        member.Status = RiderStatus.Emergency;
        member.LastLat = req.Lat;
        member.LastLng = req.Lng;
        member.LastLocationAt = DateTime.UtcNow;

        var emergency = new Emergency
        {
            RideId = rideId,
            UserId = userId,
            Type = type,
            Lat = req.Lat,
            Lng = req.Lng,
            Notes = req.Notes
        };
        _db.Emergencies.Add(emergency);

        var recipients = await _db.RideMembers.Where(m => m.RideId == rideId).Select(m => m.UserId).ToListAsync();
        var alert = CreateAlert(
            rideId, AlertType.Emergency,
            $"{member.User.DisplayName} needs help: {type}",
            recipients,
            JsonSerializer.Serialize(new { emergency.Id, type, req.Lat, req.Lng }),
            userId);
        _db.Alerts.Add(alert);
        await _db.SaveChangesAsync();

        var others = await _db.RideMembers
            .Where(m => m.RideId == rideId && m.UserId != userId)
            .Include(m => m.User)
            .ToListAsync();

        var payload = others.Select(o =>
        {
            double? dist = null;
            if (o.LastLat is not null && o.LastLng is not null)
                dist = GeoMath.HaversineMeters(req.Lat, req.Lng, o.LastLat.Value, o.LastLng.Value);
            return new
            {
                o.UserId,
                DistanceMeters = dist
            };
        });

        await Clients.Group(GroupName(rideId)).SendAsync("EmergencyRaised", new
        {
            EmergencyId = emergency.Id,
            UserId = userId,
            DisplayName = member.User.DisplayName,
            Type = type.ToString(),
            Lat = req.Lat,
            Lng = req.Lng,
            Notes = req.Notes,
            Distances = payload
        });
        await Clients.Group(GroupName(rideId)).SendAsync("AlertRaised", ToAlertDto(alert));
        await _push.SendToUsersAsync(others.Select(o => o.UserId), "Emergency", alert.Message);
    }

    public async Task AcknowledgeEmergency(Guid rideId, Guid emergencyId)
    {
        var userId = GetUserId();
        var member = await _db.RideMembers.Include(m => m.User)
            .FirstOrDefaultAsync(m => m.RideId == rideId && m.UserId == userId)
            ?? throw new HubException("Not a member");

        var emergency = await _db.Emergencies
            .Include(e => e.User)
            .FirstOrDefaultAsync(e => e.Id == emergencyId && e.RideId == rideId)
            ?? throw new HubException("Emergency not found");

        if (emergency.AcknowledgedByUserId is null)
        {
            emergency.AcknowledgedByUserId = userId;
            emergency.AcknowledgedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        await Clients.Group(GroupName(rideId)).SendAsync("EmergencyAcknowledged", new
        {
            EmergencyId = emergency.Id,
            AcknowledgedByUserId = emergency.AcknowledgedByUserId,
            AcknowledgedByName = member.User.DisplayName,
            AcknowledgedAt = emergency.AcknowledgedAt
        });
    }

    public async Task ResolveEmergency(Guid rideId, Guid emergencyId)
    {
        var userId = GetUserId();
        _ = await _db.RideMembers.FirstOrDefaultAsync(m => m.RideId == rideId && m.UserId == userId)
            ?? throw new HubException("Not a member");

        var emergency = await _db.Emergencies
            .FirstOrDefaultAsync(e => e.Id == emergencyId && e.RideId == rideId)
            ?? throw new HubException("Emergency not found");

        emergency.IsResolved = true;
        emergency.AcknowledgedByUserId ??= userId;
        emergency.AcknowledgedAt ??= DateTime.UtcNow;

        var rider = await _db.RideMembers.FirstOrDefaultAsync(m => m.RideId == rideId && m.UserId == emergency.UserId);
        if (rider is not null && rider.Status == RiderStatus.Emergency)
            rider.Status = RiderStatus.Riding;

        await _db.SaveChangesAsync();
        await Clients.Group(GroupName(rideId)).SendAsync("EmergencyResolved", new { EmergencyId = emergency.Id });
        await Clients.Group(GroupName(rideId)).SendAsync("RiderStatusChanged", new
        {
            UserId = emergency.UserId,
            Status = RiderStatus.Riding.ToString()
        });
    }

    public async Task<RejoinTargetDto> RequestRejoinTarget(Guid rideId, RejoinRequest req)
    {
        var userId = GetUserId();
        var ride = await _db.Rides
            .Include(r => r.Members).ThenInclude(m => m.User)
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.Id == rideId)
            ?? throw new HubException("Ride not found");

        var me = ride.Members.FirstOrDefault(m => m.UserId == userId)
                 ?? throw new HubException("Not a member");

        if (me.LastLat is null || me.LastLng is null)
            throw new HubException("No location yet");

        double targetLat, targetLng;
        string label, targetType;

        if (string.Equals(req.Target, "next_stop", StringComparison.OrdinalIgnoreCase))
        {
            var next = ride.Stops.OrderBy(s => s.SortOrder).FirstOrDefault();
            if (next is null)
            {
                if (ride.DestinationLat is double dLat && ride.DestinationLng is double dLng)
                {
                    targetLat = dLat;
                    targetLng = dLng;
                    label = ride.DestinationName ?? "Destination";
                }
                else
                {
                    targetLat = ride.MeetLat;
                    targetLng = ride.MeetLng;
                    label = ride.MeetPointName;
                }
            }
            else
            {
                targetLat = next.Lat;
                targetLng = next.Lng;
                label = next.Name;
            }
            targetType = "next_stop";
        }
        else
        {
            var others = ride.Members
                .Where(m => m.UserId != userId && m.LastLat is not null)
                .ToList();
            if (others.Count == 0)
            {
                targetLat = ride.MeetLat;
                targetLng = ride.MeetLng;
                label = "Meeting point";
            }
            else
            {
                var lead = others.FirstOrDefault(m => m.Role == RideRole.Leader) ?? others.First();
                // Prefer cluster centroid of others
                var centroid = GeoMath.Centroid(others.Select(o => new GeoPoint(o.LastLat!.Value, o.LastLng!.Value)));
                targetLat = centroid.Lat;
                targetLng = centroid.Lng;
                label = $"Group (near {lead.User.DisplayName})";
            }
            targetType = "group";
        }

        var directions = await _maps.GetDirectionsAsync(me.LastLat.Value, me.LastLng.Value, targetLat, targetLng);
        return new RejoinTargetDto(
            targetType,
            label,
            targetLat,
            targetLng,
            directions?.DistanceMeters ?? GeoMath.HaversineMeters(me.LastLat.Value, me.LastLng.Value, targetLat, targetLng),
            directions?.DurationSeconds ?? 0,
            directions?.EncodedPolyline);
    }

    private Guid GetUserId()
    {
        var sub = Context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                  ?? Context.User?.FindFirst("sub")?.Value
                  ?? throw new HubException("Unauthorized");
        return Guid.Parse(sub);
    }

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
