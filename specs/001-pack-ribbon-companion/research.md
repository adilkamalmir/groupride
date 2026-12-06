# Phase 0 Research: GroupRide Pack-Ribbon Companion

**Feature**: `001-pack-ribbon-companion` | **Date**: 2026-12-05

## 1. Route-Corridor Projection & Pack-Span Cohesion Engine

- **Decision**: Extend `GroupRide.Cohesion` (pure C#, zero external dependencies) with a `RouteProjector` and upgraded `PackCohesionEvaluator` that projects each active rider's GPS coordinates onto the planned route polyline using local tangent-plane (equirectangular) segment projection, computing `AlongRouteMeters`, `LateralOffRouteMeters`, and pairwise `AheadBehindMeters`, plus slicing the route polyline between `[PackStartMeters, PackEndMeters]` for the Green/Yellow/Red pack ribbon. Fall back cleanly to Haversine majority-cluster spread when a ride has no predefined `RoutePolyline`.
- **Rationale**: Keeping projection and cohesion math pure in `GroupRide.Cohesion` makes all thresholds (Green ≤250 m, Yellow 250–500 m or 30–60 s stale, Red >500 m for ≥45 s / >150 m off-route for ≥30 s / >60 s offline) deterministically unit-testable in `tests/GroupRide.Cohesion.Tests` without needing a map API or database, and ensures all connected clients render the exact same pack-ribbon color and span.
- **Alternatives considered**:
  - *Client-only calculation*: Rejected because peers could disagree on pack state or split alerts depending on packet timing, and leader regroup suggestions happen server-side.
  - *External map-matching API (Google Roads / Mapbox)*: Rejected due to per-ping latency, recurring API cost, and failure in intermittent cellular conditions.

## 2. Server-Side Staleness & Dead-Zone Heartbeat Detection

- **Decision**: Add an ASP.NET Core `BackgroundService` (`StalenessMonitorService`) ticking every 10 seconds across active (`RideStatus.Live`) rides to evaluate `(UtcNow - LastLocationAt)` per active participant. When a rider crosses 30 s without updates (`Stale` → Yellow) or 60 s (`Offline` → Red + `ContactLost` alert), broadcast an updated `PackCohesionUpdated` payload to the SignalR ride group even if no new `UpdateLocation` messages arrive.
- **Rationale**: The existing `RideHub` only runs cohesion evaluation inside `UpdateLocation`. If a rider loses cellular coverage—or if multiple riders enter a dead zone—no incoming ping triggers staleness evaluation. A lightweight 10 s background sweep guarantees honest stale/last-known transitions within spec limits (`SC-002`, `SC-003`).
- **Alternatives considered**:
  - *Client-side timers only*: Helpful as a secondary UI ticker for smooth `"Last seen 2m ago"` labels, but insufficient alone for recording `ContactLost` timeline events and notifying backgrounded riders.
  - *Redis keyspace expiry notifications*: Adds operational coupling when running in local/in-memory mode without Redis.

## 3. Ride Progress Metrics, Moving Time & Pause/Resume

- **Decision**: Add `RiderStatus.Paused` and persist `MovingTimeSeconds` and `PausedAt` on `RideMember` (updating moving time on incoming location pings when not paused and speed ≥0.5 m/s), while mirroring a local 1-second timer in Flutter for smooth UI ticking. Compute `distanceCompletedKm`, `distanceRemainingKm` (`max(0, totalRouteDistanceKm - alongRouteKm)` when a planned route exists, else `null`), `completionPercent`, and `averageSpeedKmh` (`distanceCompletedKm / (movingTimeSeconds / 3600)`).
- **Rationale**: Matches the uploaded live-ride progress sheet (`11.6 km completed`, `11.6 of 28.4 km`, `41%`, `24.0 km/h average`, `29:00 Moving time`, `16.8 km remaining`) and survives app reconnects without resetting moving time.
- **Alternatives considered**:
  - *Pure client-only progress state*: Loses moving time if the app restarts mid-ride and prevents peers from clearly distinguishing an intentionally paused rider from a sudden roadside stop.

## 4. One-Tap Peer Check-In ("Wave") with Cooldown

- **Decision**: Add a `SendWave(Guid rideId, Guid targetUserId)` SignalR hub method guarded by an in-memory per-ride cooldown dictionary (`30 seconds` per `(rideId, senderId, targetUserId)`), broadcasting a lightweight `WaveReceived` event to the ride group (or target user) and returning cooldown feedback to the sender.
- **Rationale**: Satisfies the one-tap `"Send Mia a wave"` interaction from the mockup (`FR-020`, `SC-007`) with zero database bloat and built-in spam protection so riders aren't distracted while moving.
- **Alternatives considered**:
  - *Persisting every wave as a full DB Alert row*: Unnecessary clutter in the post-ride timeline and extra DB writes on the hot path.

## 5. Background Location Resilience, Battery Tuning & Eyes-Up Alerts

- **Decision**: Upgrade `LocationService` (`apps/mobile/lib/services/location_service.dart`) to use platform-specific `geolocator` settings: `AppleSettings(accuracy: LocationAccuracy.high, distanceFilter: 15, pauseLocationUpdatesAutomatically: false, allowBackgroundLocationUpdates: true, showBackgroundLocationIndicator: true)` on iOS and `AndroidSettings(accuracy: LocationAccuracy.high, distanceFilter: 15, foregroundNotificationConfig: ...)` on Android. Add `flutter_local_notifications` to deliver audible/banner alerts for splits, lost contact, waves, and Need Help when the app is backgrounded or locked, while retaining the existing `IPushSender` abstraction for future APNs/FCM integration.
- **Rationale**: Switching from `bestForNavigation` + `distanceFilter: 5` to `high` + `distanceFilter: 15` (with 8–10 s ping cadence) substantially lowers GPS/CPU wake-ups for 2–3 hour rides (`FR-017`, `SC-005`) while maintaining <15 m accuracy. Local notifications fired from the active background location + SignalR session deliver eyes-up alerts without requiring paid/configured push certificates for personal/local-group testing.
- **Alternatives considered**:
  - *APNs/FCM-only push notifications*: Requires Apple Developer push key + Firebase setup before a local personal test ride can even run; still supported later via `IPushSender`.

## 6. Minimalist Map Canvas, Pack-Ribbon Layers & Non-Overlapping Peer Callouts

- **Decision**: Render the live map in `flutter_map` (`v7.0.2`) using clean light map tiles (CartoDB Positron / light vector-style raster tiles with OSM fallback) and strict visual layering:
  1. Remaining planned route as a dashed polyline (`StrokePattern.dashed`) from current rider to finish flag.
  2. Completed route segment as a solid polyline from start hollow-circle marker to current rider.
  3. **Pack-span ribbon** as a prominent translucent-halo + solid polyline along `[packStartMeters, packEndMeters]` colored Green (`#22C55E`), Yellow (`#F59E0B`), or Red (`#EF4444`).
  4. Start/finish markers, pulsing self dot, distinct Leader/Sweep/Rider dots/avatars, and dimmed/red last-known markers for unreachable riders.
  5. Single prioritized peer callout chip (`"Mia · 3.2 km ahead"` / `"Alex · Last seen 2m ago"`) chosen by priority: Need Help → Unreachable/Separated → Tapped rider → Nearest peer ahead/behind (`FR-021`).
  Pair with a `DraggableScrollableSheet` rendering the exact bottom ride-progress sheet, contextual pill CTA (`Send <Name> a wave`, switching to `Rejoin Group` when self is separated), and circular Pause/Resume control.
- **Rationale**: Directly fulfills the uploaded visual mockup and single-glance readability (`SC-004`) using existing `flutter_map` dependencies with zero paid map SDK licensing.
- **Alternatives considered**:
  - *Mapbox / Apple MapKit native views*: Introduces SDK licensing/billing keys (Mapbox) or breaks cross-platform Flutter parity (MapKit).

## 7. External Navigation Handoff & Non-Emergency Compliance

- **Decision**: Use `url_launcher` with platform-aware deep links (`https://maps.apple.com/?daddr=<lat>,<lng>&dirflg=d` on iOS; `https://www.google.com/maps/dir/?api=1&destination=<lat>,<lng>&travelmode=driving` on Android) for one-tap "Rejoin Group". Add a concise consent & non-emergency disclaimer modal before first active-ride tracking and a direct native emergency call button (`tel:911` / local emergency dialer via `url_launcher`) inside the "Need Help" sheet (`FR-012`, `FR-013`).
- **Rationale**: Keeps turn-by-turn navigation cleanly out of scope (`Option A`) while meeting Apple Guideline 5.1.5 non-emergency and location-consent boundaries.

## 8. Repository Baseline Cleanup Prerequisite

- **Decision**: Resolve the 6 currently conflicted working-tree files (`create_ride_screen.dart`, `live_ride_screen.dart`, `local_places_fallback.dart`, `ride_map_view.dart`, `GoogleMapsProvider.cs`, `LocalMapProvider.cs`) as the very first implementation step so both `dotnet test` and `flutter test` build cleanly before feature work begins.
- **Rationale**: Unmerged `<<<<<<< HEAD` markers currently exist in `live_ride_screen.dart` and five sibling files; leaving them unresolved blocks compilation and testing.
