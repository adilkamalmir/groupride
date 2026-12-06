# Implementation Plan: GroupRide Pack-Ribbon Companion

**Branch**: `001-pack-ribbon-companion` | **Date**: 2026-12-05 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/001-pack-ribbon-companion/spec.md`

## Summary

Evolve the existing cross-platform GroupRide `v1.0.0-pre` Flutter + ASP.NET Core 8 prototype into the approved **Pack-Ribbon Companion** for casual 3–8 rider motorcycle groups. On the backend, upgrade `GroupRide.Cohesion` with route-corridor projection (`AlongRouteMeters`, `LateralOffRouteMeters`, Green/Yellow/Red pack-span slicing), add a 10-second `StalenessMonitorService` for honest rural dead-zone detection (30 s Stale / 60 s Offline last-known), add Pause/MovingTime tracking and rate-limited one-tap Wave check-ins on `RideHub`, and add `POST /api/rides/{id}/leave` plus Sweep end-ride fallback. On mobile, resolve existing working-tree conflicts, redesign `LiveRideScreen` around the minimalist light map mockup (floating title/friend-count chip, completed vs. dashed remaining route, Green/Yellow/Red pack-span ribbon, prioritized peer ahead/behind & `"Last seen"` callouts, collapsible bottom ride-progress sheet with km completed/remaining/% bar/average speed/moving time, one-tap `"Send … a wave"` / `"Rejoin Group"`, and Pause/Resume button), harden iOS/Android background location + local notifications for 2–3 hour rides, and enforce onboarding consent and non-emergency disclaimers.

## Technical Context

**Language/Version**: C# / .NET 8 (`net8.0`, ASP.NET Core 8) for backend; Dart `^3.12.2` / Flutter for mobile  
**Primary Dependencies**: ASP.NET Core SignalR, Entity Framework Core 8 (Npgsql / PostgreSQL 16), optional Redis (`ILocationStore`); Flutter `flutter_map: ^7.0.2`, `latlong2`, `geolocator: ^13.0.2`, `signalr_netcore: ^1.4.0`, `provider`, `qr_flutter`, `share_plus`, `url_launcher`, `connectivity_plus`, plus `flutter_local_notifications` (new) for background eyes-up alerts  
**Storage**: PostgreSQL 16 (rides, members, stops, pings, alerts, emergencies, timelines); optional Redis hot window (with `InMemoryLocationStore` fallback); local JSON file (`location_buffer.json`) on device for offline ping buffering  
**Testing**: xUnit (`dotnet test tests/GroupRide.Cohesion.Tests`) for pure cohesion/route-projection/staleness unit tests and API integration tests; `flutter test` for mobile widget and state tests; multi-device field validation via `docs/FIELD_CHECKLIST.md`  
**Target Platform**: iOS (15+) and Android smartphones (cross-platform Flutter); macOS/Linux backend host  
**Project Type**: Mobile + API (`apps/mobile` Flutter client + `src/GroupRide.*` ASP.NET Core backend)  
**Performance Goals**: Pack cohesion evaluation <10 ms per ping for 3–8 rider rides; staleness sweep every 10 s; live UI map updates within 1–2 s of ping receipt; single-glance readability (<2 s)  
**Constraints**: Continuous 2–3 hour outdoor ride survivability without OS background location kills or thermal throttling (`LocationAccuracy.high`, `distanceFilter: 15`, 8–10 s ping cadence); honest dead-zone handling (never show stale >30 s positions as live); zero subscription paywalls or social feeds; strict ride-member privacy scoping; explicit non-emergency compliance (Apple Guideline 5.1.5)  
**Scale/Scope**: Personal/local-group utility supporting casual 3–8 rider motorcycle groups (up to ~20 concurrent rides per small self-hosted instance); 6 prioritized user stories, 21 functional requirements, 7 success criteria

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

- **Constitution file status**: `.specify/memory/constitution.md` is currently an unfilled project template with no ratified project-specific principles yet.
- **Pre-Phase 0 Gate**: **PASS** (no ratified constitution violations; assessment guardrails from `.specify/assessments/groupride/decision.md` applied as working constraints: small appetite, evolve existing cross-platform codebase, no turn-by-turn nav replacement, no social network, non-emergency compliance).
- **Post-Phase 1 Design Re-Check**: **PASS** — Phase 1 design keeps cohesion logic pure and unit-testable in `GroupRide.Cohesion`, adds only one minimal mobile package (`flutter_local_notifications`), requires no new infrastructure services beyond existing PostgreSQL/optional Redis, and stays strictly within Option A boundaries.

## Project Structure

### Documentation (this feature)

```text
specs/001-pack-ribbon-companion/
├── plan.md              # This file (/speckit-plan command output)
├── research.md          # Phase 0 output (/speckit-plan command)
├── data-model.md        # Phase 1 output (/speckit-plan command)
├── quickstart.md        # Phase 1 output (/speckit-plan command)
├── contracts/           # Phase 1 output (/speckit-plan command)
│   ├── rest-api.md
│   └── signalr-hub.md
├── checklists/
│   └── requirements.md  # Spec quality checklist (/speckit-specify output)
└── tasks.md             # Phase 2 output (/speckit-tasks command - NOT created by /speckit-plan)
```

### Source Code (repository root)

```text
src/
├── GroupRide.Domain/
│   ├── Entities/            # Ride.cs, RideMember.cs (extended with route distance, thresholds, pause/moving time, leftAt)
│   ├── Enums/               # RiderStatus.cs (+Paused), AlertType.cs (+ContactLost, +Wave)
│   └── Interfaces/
├── GroupRide.Cohesion/
│   ├── Models.cs            # PackCohesionSnapshot, RiderCohesionStatus, CohesionLevel
│   ├── RouteProjector.cs    # NEW: tangent-plane polyline projection & pack-span ribbon slicing
│   ├── PackCohesionEvaluator.cs  # NEW/upgraded: Green/Yellow/Red along-route, off-route & staleness evaluation
│   ├── CohesionStateTracker.cs   # Extended: per-rider split/off-route/offline debounce & edge transitions
│   ├── SplitDetector.cs     # Retained fallback for unplanned rides without RoutePolyline
│   └── FuelAnalyzer.cs
├── GroupRide.Infrastructure/
│   ├── Data/                # AppDbContext.cs + EF Core migration for new Ride/RideMember columns
│   └── Services/            # Resolve conflicts in GoogleMapsProvider.cs & LocalMapProvider.cs
└── GroupRide.Api/
    ├── Dtos/Dtos.cs         # Extended RideDto, MemberDto, PackCohesionDto, WaveAckDto
    ├── Endpoints/           # RideEndpoints.cs (+POST /leave, Sweep fallback on /end, privacy checks)
    ├── Hubs/RideHub.cs      # +PackCohesionUpdated, +SetPaused, +SendWave (30s cooldown), +RiderLeft/RideEnded
    ├── Services/
    │   ├── StalenessMonitorService.cs  # NEW: 10s BackgroundService for Stale/Offline dead-zone detection
    │   ├── WaveCooldownTracker.cs      # NEW: in-memory 30s per-(ride,sender,target) wave throttle
    │   └── DemoRideSimulator.cs        # Updated to exercise Green -> Yellow -> Red -> Green ribbon states
    └── Program.cs

tests/
└── GroupRide.Cohesion.Tests/
    ├── RouteProjectorTests.cs          # NEW: along-route offset, off-route lateral distance, ribbon slice tests
    ├── PackCohesionEvaluatorTests.cs   # NEW: Green/Yellow/Red, debounce, staleness, unplanned fallback tests
    ├── SplitDetectorTests.cs
    └── LocalMapProviderLocationTests.cs

apps/mobile/
├── pubspec.yaml             # Add flutter_local_notifications
└── lib/
    ├── models/models.dart   # PackCohesionSnapshot, RiderCohesionStatus, WaveEvent, RideProgressMetrics
    ├── services/
    │   ├── location_service.dart       # Platform AppleSettings/AndroidSettings, offline banner state, adaptive cadence
    │   ├── notification_service.dart   # NEW: local eyes-up notifications for split/offline/wave/help
    │   ├── ride_realtime_service.dart  # Handle PackCohesionUpdated, WaveReceived, RiderLeft, RideEnded
    │   ├── ride_service.dart           # leaveRide(), updated DTO parsing
    │   └── local_places_fallback.dart  # Resolve conflict
    ├── screens/
    │   ├── create_ride_screen.dart     # Resolve conflict; optional destination for spontaneous rides
    │   ├── ride_lobby_screen.dart      # First-time active-ride consent & non-emergency disclaimer modal
    │   ├── live_ride_screen.dart       # Resolve conflict; mockup layout, pack-ribbon map + progress sheet + wave/pause
    │   └── timeline_screen.dart        # Private summary including ContactLost/Split/Regroup/Help events
    └── widgets/
        ├── app_map_style.dart          # Clean minimalist light tile style + OSM fallback
        ├── ride_map_view.dart          # Resolve conflict; completed/dashed route, Green/Yellow/Red ribbon, peer callouts
        ├── ride_progress_sheet.dart    # NEW: collapsible mockup bottom sheet (km, % bar, avg speed, moving time, wave, pause)
        ├── peer_callout_chip.dart      # NEW: prioritized non-overlapping "Mia · 3.2 km ahead" / "Last seen" pill
        ├── need_help_sheet.dart        # NEW: non-emergency disclaimer + native emergency dialer button
        └── rider_letter_marker.dart
```

**Structure Decision**: Retain the existing Mobile + API repository layout (`apps/mobile/` + `src/GroupRide.*` + `tests/GroupRide.Cohesion.Tests/`). All core pack-ribbon math and cohesion rules live in `src/GroupRide.Cohesion` for deterministic server-side evaluation and fast xUnit coverage, while `apps/mobile` focuses on clean mockup presentation, background GPS resilience, local notifications, and external Maps handoff.

## Complexity Tracking

No constitution violations to justify.
