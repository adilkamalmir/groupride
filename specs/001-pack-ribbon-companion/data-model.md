# Data Model: GroupRide Pack-Ribbon Companion

**Feature**: `001-pack-ribbon-companion` | **Date**: 2026-12-05

## 1. Persistent Entities (PostgreSQL / EF Core)

### `Ride` (existing entity — extended)
Represents a planned, active, or completed group ride.

| Field | Type | Default / Constraints | Notes |
|---|---|---|---|
| `Id` | `Guid` | PK | Existing |
| `Name` | `string` | Required, max 120 chars | Ride title shown in floating map chip |
| `StartAt` | `DateTime` (UTC) | Required | Scheduled start time |
| `Status` | `RideStatus` | `Open` (`Draft`, `Open`, `Live`, `Completed`) | Existing |
| `CreatedByUserId` | `Guid` | FK → `User` | Existing |
| `MeetPointName`, `MeetLat`, `MeetLng` | `string`, `double`, `double` | Required | Start marker |
| `DestinationName`, `DestinationLat`, `DestinationLng` | `string?`, `double?`, `double?` | Optional for spontaneous rides | Finish marker |
| `RoutePolyline` | `string?` | JSON `[{lat,lng}]` or encoded polyline | Planned route corridor |
| `TotalRouteDistanceKm` | `double?` | **New** — computed from `RoutePolyline` | Drives progress bar & remaining km |
| `WarningThresholdMeters` | `double` | **New** — default `250` | Green → Yellow along-route stretch |
| `SplitThresholdMeters` | `double` | Existing — default `500` | Yellow → Red along-route separation |
| `SplitDurationSeconds` | `int` | Existing — default `45` | Debounce window for on-route split |
| `OffRouteThresholdMeters` | `double` | **New** — default `150` | Lateral off-route deviation trigger |
| `OffRouteDurationSeconds` | `int` | **New** — default `30` | Debounce window for missed turn |
| `StaleThresholdSeconds` | `int` | **New** — default `30` | Live → Stale (Yellow) |
| `OfflineThresholdSeconds` | `int` | **New** — default `60` | Stale → Unreachable/Last Known (Red) |
| `PingIntervalSeconds` | `int` | Existing — default `8` | Client telemetry interval |
| `StartedAt`, `CompletedAt`, `CreatedAt` | `DateTime?` | UTC | Existing |

### `RideMember` (existing entity — extended)
Represents a rider enrolled in a specific ride (strictly private to invited participants).

| Field | Type | Default / Constraints | Notes |
|---|---|---|---|
| `Id` | `Guid` | PK | Existing |
| `RideId`, `UserId` | `Guid`, `Guid` | Unique composite `(RideId, UserId)` | Existing |
| `Role` | `RideRole` | `Leader`, `Sweep`, `Rider` | Existing; Sweep can end ride if Leader unreachable |
| `InviteStatus` | `InviteStatus` | `Invited`, `Accepted`, `Declined` | Existing |
| `Status` | `RiderStatus` | `Riding`, `Stopped`, `Emergency`, `FuelNeeded`, **`Paused`** | **Extended** with `Paused = 4` |
| `Attended` | `bool` | Default `false` | Existing |
| `JoinedAt` | `DateTime` | UTC | Existing |
| `LeftAt` | `DateTime?` | **New** — nullable UTC | Set when rider explicitly leaves an active ride; stops broadcasts |
| `LastLat`, `LastLng`, `LastSpeedMps`, `LastHeading`, `LastLocationAt` | `double?`, `DateTime?` | Nullable | Last known coordinates & contact time |
| `DistanceSinceStartKm` | `double` | Default `0` | Existing — cumulative completed distance |
| `MovingTimeSeconds` | `double` | **New** — default `0` | Accumulated when `!Paused` and moving (`speed >= 0.5 m/s`) |
| `PausedAt` | `DateTime?` | **New** — nullable UTC | Non-null while rider is paused |
| `LastAlongRouteMeters` | `double?` | **New** — nullable | Latest projected offset along `RoutePolyline` |
| `LastLateralOffRouteMeters` | `double?` | **New** — nullable | Latest perpendicular distance from `RoutePolyline` |

### `LocationPing`, `RideStop`, `Invite`, `Alert`, `Emergency`, `RideTimeline`, `BikeProfile`, `User`
Retained from existing schema with two enum extensions:
- `RiderStatus`: adds `Paused = 4`.
- `AlertType`: adds `ContactLost = 6`, `Wave = 7`.

## 2. In-Memory / Computed Domain Models (`GroupRide.Cohesion` & Hub DTOs)

### `PackCohesionSnapshot`
Computed on every `UpdateLocation` and every 10 s `StalenessMonitorService` tick for live rides.

| Field | Type | Description |
|---|---|---|
| `RideId` | `Guid` | Target live ride |
| `Level` | `CohesionLevel` | `Waiting` (<2 active riders) \| `Green` \| `Yellow` \| `Red` |
| `PackStartMeters` | `double?` | Trailing active rider offset along route (`null` if unplanned) |
| `PackEndMeters` | `double?` | Leading active rider offset along route (`null` if unplanned) |
| `PackSpanPolyline` | `List<GeoPoint>` | Sliced route points between `[PackStartMeters, PackEndMeters]` for ribbon rendering |
| `PackSpreadMeters` | `double` | Max along-route span (or max Haversine spread if unplanned) |
| `Summary` | `string` | Human-readable status summary |
| `Riders` | `List<RiderCohesionStatus>` | Per-rider projection, freshness, and separation details |
| `EvaluatedAt` | `DateTime` | UTC evaluation timestamp |

### `RiderCohesionStatus`

| Field | Type | Description |
|---|---|---|
| `UserId` | `Guid` | Rider ID |
| `DisplayName` | `string` | Display name |
| `Role` | `string` | `Leader` \| `Sweep` \| `Rider` |
| `Status` | `string` | `Riding` \| `Stopped` \| `Paused` \| `FuelNeeded` \| `Emergency` |
| `Lat`, `Lng` | `double` | Latest / last known coordinates |
| `AlongRouteMeters` | `double?` | Projected progress along planned route |
| `LateralOffRouteMeters` | `double?` | Distance off planned route |
| `Freshness` | `string` | `Live` (≤30 s) \| `Stale` (30–60 s) \| `Offline` (>60 s) |
| `SecondsSinceLastContact` | `int` | Seconds elapsed since `LastLocationAt` |
| `IsOffRoute` | `bool` | `true` when `LateralOffRouteMeters > 150` for ≥30 s |
| `IsSeparated` | `bool` | `true` when >500 m behind pack for ≥45 s, `IsOffRoute`, or `Freshness == Offline` |
| `SeparationReason` | `string?` | `"behind"` \| `"off_route"` \| `"offline"` \| `null` |
| `DistanceCompletedKm` | `double` | Rider's completed ride distance |
| `MovingTimeSeconds` | `double` | Rider's accumulated moving seconds |

### `WaveCooldownEntry` (In-Memory)
- Key: `(Guid RideId, Guid SenderUserId, Guid TargetUserId)`
- Value: `DateTime LastSentUtc`
- Validation rule: reject/throttle waves sent within `30 seconds` of `LastSentUtc` for the same key (`FR-020`).

## 3. State Transitions

### Pack Cohesion Level
```text
Waiting (<2 active riders with positions)
   │ (>=2 active riders)
   ▼
Green (all active riders Live, on-route <=150m, spread <=250m)
   │ (spread 250–500m OR any rider Stale 30–60s)
   ▼
Yellow (early warning ribbon; no split alarm spam)
   │ (any rider >500m for >=45s OR >150m off-route for >=30s OR Offline >60s)
   ▼
Red (confirmed separation / contact lost; triggers debounced alert + leader regroup suggestion)
   │ (all active riders back Live, on-route, within <=500m / <=250m)
   ▼
Yellow / Green (emits Rejoined alert on Red -> Green/Yellow recovery)
```

### Rider Freshness
```text
Live (0–30s since LastLocationAt)
  ──(>30s no ping)──▶ Stale (30–60s; Yellow indicator + elapsed label)
  ──(>60s no ping)──▶ Offline (>60s; Red last-known pin + "Last seen Xm ago" + ContactLost alert)
  ──(new ping received)──▶ Live (flushes buffered trail points)
```

### Privacy & Lifecycle Rules
- Location updates are rejected unless `Ride.Status == Live` and `RideMember.LeftAt == null` (`FR-013`, `FR-014`).
- Leaving a ride sets `RideMember.LeftAt = UtcNow`, removes the connection from the SignalR ride group, and immediately stops client GPS tracking.
- Ending a ride (permitted for `Leader`, or `Sweep` when Leader is `Offline` or has left per `FR-015`) sets `Ride.Status = Completed`, stops tracking for all clients, and generates the private `RideTimeline`.
- **Spec terminology mapping**: Spec ride states `Planned / Active / Ended` map to `RideStatus.Open (or Draft) / Live / Completed`; spec participant state `Left` maps to `RideMember.LeftAt != null`, and `Paused` maps to `RiderStatus.Paused`.
