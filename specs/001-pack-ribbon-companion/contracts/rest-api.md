# REST API Contract: GroupRide Pack-Ribbon Companion

**Base URL**: `/api` | **Auth**: Bearer JWT (all `/api/rides` routes require authentication and ride-membership authorization per `FR-014`)

## Rides Endpoints (`/api/rides`)

### `POST /api/rides` — Create Ride (`FR-001`, `FR-002`)
- **Request**: `CreateRideRequest` (existing fields; `DestinationName`/`DestinationLat`/`DestinationLng` may be omitted/empty for spontaneous rides; optional threshold overrides default to `warningThresholdMeters: 250`, `splitThresholdMeters: 500`, `splitDurationSeconds: 45`, `offRouteThresholdMeters: 150`, `offRouteDurationSeconds: 30`, `staleThresholdSeconds: 30`, `offlineThresholdSeconds: 60`).
- **Response `201 Created`**: `RideDto` including computed `totalRouteDistanceKm` (null if no route polyline), `inviteToken`, `stops`, and `members`.

### `GET /api/rides` & `GET /api/rides/{id}` — List / Fetch Member Rides (`FR-014`)
- **Authorization**: Strictly returns rides where the authenticated user is a member; `403 Forbidden` otherwise.
- **Response `200 OK`**: `RideDto` (extended with `totalRouteDistanceKm`, `warningThresholdMeters`, `offRouteThresholdMeters`, `offRouteDurationSeconds`, `staleThresholdSeconds`, `offlineThresholdSeconds`, and extended `MemberDto` fields: `movingTimeSeconds`, `isPaused`, `leftAt`, `distanceSinceStartKm`).

### `POST /api/rides/{id}/start` — Start Ride (`FR-015`)
- **Authorization**: Ride `Leader` (or `Sweep` if Leader is not active).
- **Behavior**: Transitions `Ride.Status` → `Live`, sets `StartedAt = UtcNow`, broadcasts `RideStarted` to SignalR group.
- **Response `200 OK`**: Updated `RideDto`.

### `POST /api/rides/{id}/leave` — Leave Active Ride (**New**, `FR-013`, `FR-015`)
- **Authorization**: Any authenticated member of the ride.
- **Behavior**: Sets `RideMember.LeftAt = UtcNow`, excludes rider from subsequent cohesion checks, broadcasts `RiderLeft` to SignalR group.
- **Response `200 OK`**: `{ "rideId": "...", "leftAt": "2026-12-05T..." }`.

### `POST /api/rides/{id}/end` — End Ride (`FR-015`, `FR-016`)
- **Authorization**: Ride `Leader`, **or** `Sweep` when the Leader is marked `Offline` (>60 s without contact) or has left (`LeftAt != null`).
- **Behavior**: Transitions `Ride.Status` → `Completed`, sets `CompletedAt = UtcNow`, computes and persists private `RideTimeline`, clears in-memory cohesion/wave state, broadcasts `RideEnded` to SignalR group so all clients stop location tracking immediately.
- **Response `200 OK`**: `TimelineDto`.

### `GET /api/rides/{id}/timeline` — Private Post-Ride Summary (`FR-014`, `FR-016`)
- **Authorization**: Ride members only (`403 Forbidden` for non-members).
- **Response `200 OK`**: `TimelineDto` including distance, duration, stops, attendance, and key events (`Split`, `ContactLost`, `Regroup`, `Rejoined`, `Emergency`).

### `POST /api/invites/{token}/join` — Join Ride via Invite Link / QR (`FR-002`)
- **Authorization**: Authenticated rider (no paywall, no public social profile required).
- **Response `200 OK`**: `RideDto` with caller enrolled as `Rider` (or existing role if already a member).
