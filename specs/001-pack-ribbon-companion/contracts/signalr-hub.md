# SignalR Hub Contract: `/hubs/ride`

**Transport**: ASP.NET Core SignalR WebSockets (JWT via `?access_token=...`)  
**Group Scoping**: `ride:{rideId}` — membership verified on `JoinRide` (`FR-014`).

## Client → Server Methods

| Method | Signature | Description & Rules |
|---|---|---|
| `JoinRide` | `(Guid rideId)` | Validates membership (`LeftAt == null`), joins `ride:{rideId}`, immediately sends `JoinedRide`, `RiderLocationsUpdated`, and latest `PackCohesionUpdated` to caller. |
| `LeaveRide` | `(Guid rideId)` | Removes connection from `ride:{rideId}` (does not end ride; explicit leave uses `POST /api/rides/{id}/leave`). |
| `UpdateLocation` | `(Guid rideId, LocationUpdateDto dto)` | Rejects if ride is not `Live` or member has left. Updates coordinates, `DistanceSinceStartKm`, `MovingTimeSeconds` (when not paused and `speedMps >= 0.5`), archives ping, broadcasts `RiderLocationsUpdated`, evaluates `PackCohesionEvaluator`, broadcasts `PackCohesionUpdated`, and emits debounced `AlertRaised` / `RegroupSuggested` / `FuelStatus`. |
| `SetPaused` | `(Guid rideId, bool isPaused)` (**New**) | Sets `RiderStatus.Paused` (or restores `Riding`/`Stopped`), sets/clears `PausedAt`, broadcasts `RiderStatusChanged` and updated `PackCohesionUpdated` (`FR-019`). |
| `SetStatus` | `(Guid rideId, SetStatusRequest req)` | Updates status (`Riding`, `Stopped`, `Paused`, `FuelNeeded`), broadcasts `RiderStatusChanged` (`FR-011`). |
| `SendWave` | `(Guid rideId, Guid targetUserId)` (**New**) | Enforces 30 s cooldown per `(rideId, senderId, targetUserId)`. Returns `WaveAckDto { Accepted, CooldownRemainingSeconds }`. When accepted, broadcasts `WaveReceived` (`FR-020`). |
| `RaiseEmergency` | `(Guid rideId, EmergencyRequest req)` | Sets `RiderStatus.Emergency`, persists `Emergency` + `AlertType.Emergency`, broadcasts `EmergencyRaised` and `AlertRaised` (peer coordination only — non-emergency disclaimer enforced client-side per `FR-012`). |
| `AcknowledgeEmergency` | `(Guid rideId, Guid emergencyId)` | Records first responder acknowledgment and broadcasts `EmergencyAcknowledged`. |
| `ResolveEmergency` | `(Guid rideId, Guid emergencyId)` | Resolves alert, restores rider status, broadcasts `EmergencyResolved` and `RiderStatusChanged`. |
| `RequestRejoinTarget` | `(Guid rideId, RejoinRequest req)` | Returns `RejoinTargetDto` (`group` or `next_stop` lat/lng/label) for one-tap external Apple Maps / Google Maps launch (`FR-010`). |

## Server → Client Events

### `PackCohesionUpdated` (**New** — Core Pack-Ribbon Contract)
Emitted on every `UpdateLocation`, `SetPaused`, and every 10 s `StalenessMonitorService` sweep for active rides.

```json
{
  "rideId": "uuid",
  "level": "Green | Yellow | Red | Waiting",
  "packStartMeters": 10850.0,
  "packEndMeters": 11600.0,
  "packSpreadMeters": 750.0,
  "packSpanPolyline": [
    { "lat": 45.4215, "lng": -75.6972 }
  ],
  "summary": "Mia is 3.2 km ahead",
  "evaluatedAt": "2026-12-05T15:29:00Z",
  "riders": [
    {
      "userId": "uuid",
      "displayName": "Mia",
      "role": "Leader",
      "status": "Riding",
      "lat": 45.4310,
      "lng": -75.6801,
      "alongRouteMeters": 14800.0,
      "lateralOffRouteMeters": 6.4,
      "freshness": "Live | Stale | Offline",
      "secondsSinceLastContact": 4,
      "isOffRoute": false,
      "isSeparated": false,
      "separationReason": null,
      "distanceCompletedKm": 14.8,
      "movingTimeSeconds": 1740.0
    }
  ]
}
```

### `WaveReceived` (**New**)
```json
{
  "rideId": "uuid",
  "fromUserId": "uuid",
  "fromDisplayName": "Alex",
  "toUserId": "uuid",
  "toDisplayName": "Mia",
  "sentAt": "2026-12-05T15:29:12Z"
}
```

### Existing Events (Retained)
- `JoinedRide(rideId)`
- `RiderLocationsUpdated(locations[])`
- `RiderStatusChanged({ userId, displayName, status, isPaused })`
- `AlertRaised(AlertDto)` — now includes `AlertType.ContactLost` in addition to `Split`, `Regroup`, `Rejoined`, `Emergency`, `Fuel`, `Announcement`
- `RegroupSuggested({ message, point })`
- `FuelStatus({ message, estimates })`
- `EmergencyRaised`, `EmergencyAcknowledged`, `EmergencyResolved`
- `RiderLeft({ rideId, userId, displayName })` (**New**)
- `RideEnded({ rideId, completedAt })` (**New** / unified with completion flow so all clients stop location tracking immediately)
