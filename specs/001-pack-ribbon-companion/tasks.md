---

description: "Dependency-ordered implementation tasks for GroupRide Pack-Ribbon Companion"
---

# Tasks: GroupRide Pack-Ribbon Companion

**Input**: Design documents from `/specs/001-pack-ribbon-companion/`

**Prerequisites**: `plan.md` (required), `spec.md` (required), `research.md`, `data-model.md`, `contracts/rest-api.md`, `contracts/signalr-hub.md`, `quickstart.md`

**Tests**: Unit and widget verification tasks are included in Phase 9 to validate pure cohesion math (`tests/GroupRide.Cohesion.Tests/`) and live-ride UI widgets (`apps/mobile/test/`).

**Organization**: Tasks are grouped by user story (`US1`–`US6`) in priority order so each story can be implemented and tested independently.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies on incomplete tasks)
- **[Story]**: User story label (`[US1]`–`[US6]`) for user story phases only
- Every task includes exact repository-relative file path(s)

## Path Conventions

- **Backend**: `src/GroupRide.Domain/`, `src/GroupRide.Cohesion/`, `src/GroupRide.Infrastructure/`, `src/GroupRide.Api/`, `tests/GroupRide.Cohesion.Tests/`
- **Mobile**: `apps/mobile/lib/`, `apps/mobile/test/`, `apps/mobile/ios/`, `apps/mobile/android/`
- **Docs**: `docs/`

---

## Phase 1: Setup (Baseline Cleanup & Dependencies)

**Purpose**: Clear existing working-tree merge conflicts and add minimal required dependencies so backend and mobile build cleanly before feature work starts.

- [X] T001 Resolve git merge conflict markers in `src/GroupRide.Infrastructure/Services/GoogleMapsProvider.cs` and `src/GroupRide.Infrastructure/Services/LocalMapProvider.cs` and verify `dotnet test tests/GroupRide.Cohesion.Tests` passes
- [X] T002 [P] Resolve git merge conflict markers in `apps/mobile/lib/screens/create_ride_screen.dart`, `apps/mobile/lib/screens/live_ride_screen.dart`, `apps/mobile/lib/services/local_places_fallback.dart`, and `apps/mobile/lib/widgets/ride_map_view.dart` and verify `flutter test` passes
- [X] T003 Add `flutter_local_notifications` dependency and local notification permissions/configuration in `apps/mobile/pubspec.yaml`, `apps/mobile/ios/Runner/Info.plist`, and `apps/mobile/android/app/src/main/AndroidManifest.xml`
- [X] T004 Verify clean solution and mobile dependency baseline by building `GroupRide.sln` and running `flutter pub get` in `apps/mobile/pubspec.yaml`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core domain enums, entity extensions, database migration, shared DTOs, mobile models, and SignalR client plumbing that all user stories depend on.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

- [X] T005 [P] Extend `RiderStatus` enum (see `data-model.md`: `RiderStatus.Paused`) in `src/GroupRide.Domain/Enums/RiderStatus.cs` and `AlertType` enum (see `data-model.md`: `AlertType.ContactLost`, `AlertType.Wave`) in `src/GroupRide.Domain/Enums/AlertType.cs`
- [X] T006 [P] Extend `Ride` entity (see `data-model.md`: `Ride.Name`, `Ride.StartAt`, `Ride.Status`, `Ride.CreatedByUserId`, `Ride.MeetPointName`, `Ride.MeetLat`, `Ride.MeetLng`, `Ride.DestinationName`, `Ride.DestinationLat`, `Ride.DestinationLng`, `Ride.RoutePolyline`, `Ride.TotalRouteDistanceKm`, `Ride.WarningThresholdMeters`, `Ride.SplitThresholdMeters`, `Ride.SplitDurationSeconds`, `Ride.OffRouteThresholdMeters`, `Ride.OffRouteDurationSeconds`, `Ride.StaleThresholdSeconds`, `Ride.OfflineThresholdSeconds`, `Ride.PingIntervalSeconds`, `Ride.StartedAt`, `Ride.CompletedAt`, `Ride.CreatedAt`) in `src/GroupRide.Domain/Entities/Ride.cs` and `RideMember` entity (see `data-model.md`: `RideMember.RideId`, `RideMember.UserId`, `RideMember.Role`, `RideMember.InviteStatus`, `RideMember.Status`, `RideMember.Attended`, `RideMember.JoinedAt`, `RideMember.LeftAt`, `RideMember.LastLat`, `RideMember.LastLng`, `RideMember.LastSpeedMps`, `RideMember.LastHeading`, `RideMember.LastLocationAt`, `RideMember.DistanceSinceStartKm`, `RideMember.MovingTimeSeconds`, `RideMember.PausedAt`, `RideMember.LastAlongRouteMeters`, `RideMember.LastLateralOffRouteMeters`) in `src/GroupRide.Domain/Entities/RideMember.cs`
- [X] T007 Update EF Core entity configuration in `src/GroupRide.Infrastructure/Data/AppDbContext.cs` and generate the EF Core migration for new `Ride` and `RideMember` columns under `src/GroupRide.Infrastructure/Data/Migrations/`
- [X] T008 [P] Extend REST and SignalR DTO contracts (`RideDto`, `MemberDto`, `PackCohesionDto`, `RiderCohesionStatusDto`, `WaveAckDto`, `WaveReceivedDto`) per `contracts/rest-api.md` and `contracts/signalr-hub.md` in `src/GroupRide.Api/Dtos/Dtos.cs`
- [X] T009 [P] Add Flutter domain models (`PackCohesionSnapshot`, `RiderCohesionStatus`, `WaveEvent`, `RideProgressMetrics`) and updated `Ride`/`RideMember` JSON deserializers in `apps/mobile/lib/models/models.dart`
- [X] T010 Update SignalR hub client to handle `PackCohesionUpdated`, `WaveReceived`, `RiderLeft`, and `RideEnded` events and expose `setPaused` and `sendWave` invocations per `contracts/signalr-hub.md` in `apps/mobile/lib/services/ride_realtime_service.dart`

**Checkpoint**: Foundation ready — user story implementation can now begin in priority order or in parallel.

---

## Phase 3: User Story 1 — Live Pack-Ribbon Route Map, Peer Callouts & Glanceable Cohesion Status (Priority: P1) 🎯 MVP

**Goal**: Deliver the minimalist live route map showing completed vs. dashed remaining route, Green/Yellow/Red pack-span ribbon along the planned route, distinct Leader/Sweep/Rider dots, floating ride title/friend-count chip, recenter control, and prioritized non-overlapping peer distance callouts (e.g., `"Mia · 3.2 km ahead"`).

**Independent Test**: Run a 3–8 rider live or simulated ride along a planned route and verify Green intact ribbon (≤250 m), Yellow stretch warning (250–500 m), Red separation (>500 m for ≥45 s or >150 m off-route for ≥30 s), return to Green upon regrouping, peer ahead/behind callouts, and map recenter.

### Implementation for User Story 1

- [X] T011 [P] [US1] Implement `RouteProjector` for polyline parsing, total route distance computation, tangent-plane along-route projection, lateral off-route distance, and pack-span polyline slicing in `src/GroupRide.Cohesion/RouteProjector.cs`
- [X] T012 [P] [US1] Add `CohesionLevel`, `PackCohesionSnapshot`, and `RiderCohesionStatus` records (see `data-model.md`: `PackCohesionSnapshot.Level`, `PackCohesionSnapshot.PackStartMeters`, `PackCohesionSnapshot.PackEndMeters`, `PackCohesionSnapshot.PackSpanPolyline`, `PackCohesionSnapshot.PackSpreadMeters`, `PackCohesionSnapshot.Riders`, `RiderCohesionStatus.Role`, `RiderCohesionStatus.Status`, `RiderCohesionStatus.AlongRouteMeters`, `RiderCohesionStatus.LateralOffRouteMeters`, `RiderCohesionStatus.IsOffRoute`, `RiderCohesionStatus.IsSeparated`, `RiderCohesionStatus.SeparationReason`) in `src/GroupRide.Cohesion/Models.cs`
- [X] T013 [US1] Implement `PackCohesionEvaluator` and extend `CohesionStateTracker` for Green/Yellow/Red along-route evaluation, off-route deviation debounce, `Waiting` solo state, and unplanned-ride fallback via `SplitDetector` in `src/GroupRide.Cohesion/PackCohesionEvaluator.cs` and `src/GroupRide.Cohesion/CohesionStateTracker.cs`
- [X] T014 [US1] Wire `RouteProjector` and `PackCohesionEvaluator` into `RideHub.JoinRide` and `RideHub.UpdateLocation` (persisting `data-model.md`: `RideMember.LastAlongRouteMeters`, `RideMember.LastLateralOffRouteMeters` and broadcasting `PackCohesionUpdated`) and register DI services in `src/GroupRide.Api/Hubs/RideHub.cs` and `src/GroupRide.Api/Program.cs`
- [X] T015 [P] [US1] Configure clean minimalist light map tile style with OSM fallback in `apps/mobile/lib/widgets/app_map_style.dart`
- [X] T016 [P] [US1] Build `PeerCalloutChip` widget rendering prioritized non-overlapping peer ahead/behind distance labels (`FR-021`) and tap selection in `apps/mobile/lib/widgets/peer_callout_chip.dart`
- [X] T017 [US1] Upgrade `RideMapView` and `RiderLetterMarker` with start/finish markers, solid completed vs. dashed remaining route, Green/Yellow/Red `PackSpanPolyline` ribbon overlay, pulsing self dot, distinct Leader/Sweep/Rider markers, floating ride header chip (`<Ride Name>` + `• Live ride · N friends`), back button, and recenter button in `apps/mobile/lib/widgets/ride_map_view.dart` and `apps/mobile/lib/widgets/rider_letter_marker.dart`
- [X] T018 [US1] Integrate `PackCohesionUpdated` rendering into `LiveRideScreen` and update `DemoRideSimulator` to exercise Green → Yellow → Red → Green transitions in `apps/mobile/lib/screens/live_ride_screen.dart` and `src/GroupRide.Api/Services/DemoRideSimulator.cs`

**Checkpoint**: User Story 1 (MVP) is independently functional and verifiable via demo simulator or multi-device run.

---

## Phase 4: User Story 2 — Honest Cellular Dead-Zone & Stale-Contact Handling (Priority: P1)

**Goal**: Ensure rural cellular dropouts never show stale coordinates as live by transitioning riders through Stale (30–60 s, Yellow) to Offline (>60 s, Red last-known pin + `"Last seen Xm ago"`), displaying an offline banner with local ping buffering on the disconnected device, and automatically recovering on reconnect.

**Independent Test**: Toggle Airplane Mode on one rider's phone during an active ride and verify disconnected offline banner + local buffer count, peer Yellow stale indicator at 30 s, Red unreachable last-known marker + `ContactLost` alert at 60 s, and automatic buffer flush + Live recovery within 30 s of reconnecting.

### Implementation for User Story 2

- [X] T019 [US2] Add freshness evaluation and `ContactLost` edge-transition tracking (see `data-model.md`: `RiderCohesionStatus.Freshness`, `RiderCohesionStatus.SecondsSinceLastContact`, `Ride.StaleThresholdSeconds`, `Ride.OfflineThresholdSeconds`) in `src/GroupRide.Cohesion/PackCohesionEvaluator.cs` and `src/GroupRide.Cohesion/CohesionStateTracker.cs`
- [X] T020 [US2] Implement `StalenessMonitorService` (`BackgroundService` sweeping live rides every 10 s, broadcasting `PackCohesionUpdated` and `AlertType.ContactLost` alerts) and register it in `src/GroupRide.Api/Services/StalenessMonitorService.cs` and `src/GroupRide.Api/Program.cs`
- [X] T021 [P] [US2] Expose reactive offline connectivity status (`isOffline`) and automatic buffer-flush recovery on reconnect in `apps/mobile/lib/services/location_service.dart`
- [X] T022 [US2] Render stale/unreachable last-known rider markers and 1-second ticking `"Last seen Xm ago"` callout text in `apps/mobile/lib/widgets/ride_map_view.dart` and `apps/mobile/lib/widgets/peer_callout_chip.dart`
- [X] T023 [US2] Add prominent offline status banner and buffered ping indicator on the disconnected rider's screen in `apps/mobile/lib/screens/live_ride_screen.dart`

**Checkpoint**: Both P1 core stories (US1 Pack-Ribbon + US2 Honest Dead-Zone Handling) work independently and together.

---

## Phase 5: User Story 3 — Low-Friction Ride Setup, Mixed-Device Invite & Privacy-Scoped Join (Priority: P2)

**Goal**: Enable fast ride setup (including spontaneous rides without a destination), frictionless link/QR joining across iOS and Android without paywalls or social profiles, Sweep fallback for ending a ride when the leader is unreachable, explicit consent before active-ride tracking, and immediate location shutoff when leaving or ending a ride.

**Independent Test**: Create a planned ride and a spontaneous ride, join via link/QR across mixed devices, verify non-members receive `403`, confirm consent modal before first live ride, and verify GPS stops immediately on `Leave Ride` or `End Ride`.

### Implementation for User Story 3

- [X] T024 [P] [US3] Compute and persist `Ride.TotalRouteDistanceKm` on ride creation, allow optional destination for spontaneous rides (see `data-model.md`: `Ride.DestinationName`, `Ride.DestinationLat`, `Ride.DestinationLng`, `Ride.TotalRouteDistanceKm`), add `POST /api/rides/{id}/leave` (see `data-model.md`: `RideMember.LeftAt`), add Sweep fallback authorization on `POST /api/rides/{id}/start` and `POST /api/rides/{id}/end` when Leader is inactive/offline/left (`FR-015`), and enforce member-only privacy on all ride routes per `contracts/rest-api.md` in `src/GroupRide.Api/Endpoints/RideEndpoints.cs`
- [X] T025 [P] [US3] Guard `RideHub.JoinRide` and `RideHub.UpdateLocation` to reject non-live rides and riders with `RideMember.LeftAt != null` (see `data-model.md`: `RideMember.LeftAt`), make `RideHub.RequestRejoinTarget` null-safe when a spontaneous ride has no destination (`Ride.DestinationLat == null`, falling back to group centroid or meeting point), and broadcast `RiderLeft` and `RideEnded` per `contracts/signalr-hub.md` in `src/GroupRide.Api/Hubs/RideHub.cs`
- [X] T026 [US3] Add `leaveRide()` HTTP method and parse extended `RideDto`/`MemberDto` fields in `apps/mobile/lib/services/ride_service.dart`
- [X] T027 [P] [US3] Update ride creation and invite join flows to allow optional destinations (spontaneous rides) and smooth mixed-device link/QR onboarding without paywalls in `apps/mobile/lib/screens/create_ride_screen.dart` and `apps/mobile/lib/screens/join_ride_screen.dart`
- [X] T028 [US3] Add first-time active-ride location consent and non-emergency notice modal in `apps/mobile/lib/screens/ride_lobby_screen.dart`, and wire immediate `LocationService.stop()` on `Leave Ride` and `RideEnded` in `apps/mobile/lib/screens/live_ride_screen.dart`

**Checkpoint**: Ride setup, mixed-device invite join, privacy boundaries, and clean leave/end lifecycle are independently verified.

---

## Phase 6: User Story 4 — Live Ride Progress Sheet, Pause/Resume & One-Tap Peer Check-In (Priority: P2)

**Goal**: Deliver the collapsible mockup bottom progress panel (`11.6 km completed`, linear `%` route progress bar, `km/h average`, `Moving time`, `km remaining`), single-tap circular Pause/Resume control with peer `Paused` visibility, and one-tap `"Send <Name> a wave"` peer check-in with 30-second cooldown protection.

**Independent Test**: Verify live distance/progress/speed/moving-time updates on a planned ride (and graceful omission of `%`/remaining on a spontaneous ride), toggle Pause/Resume confirming moving-time pause and peer `Paused` badge, and send a Wave confirming peer delivery and 30 s sender cooldown.

### Implementation for User Story 4

- [X] T029 [P] [US4] Implement `WaveCooldownTracker` enforcing the 30-second per-recipient cooldown (see `data-model.md`: `WaveCooldownEntry.LastSentUtc`) and register singleton in `src/GroupRide.Api/Services/WaveCooldownTracker.cs` and `src/GroupRide.Api/Program.cs`
- [X] T030 [US4] Implement `SetPaused` (updating `data-model.md`: `RideMember.Status`, `RideMember.PausedAt`, and accumulating `RideMember.MovingTimeSeconds` / exposing `RiderCohesionStatus.DistanceCompletedKm`, `RiderCohesionStatus.MovingTimeSeconds`) and `SendWave` (returning `WaveAckDto` and broadcasting `WaveReceived`) per `contracts/signalr-hub.md` in `src/GroupRide.Api/Hubs/RideHub.cs`
- [X] T031 [P] [US4] Build collapsible `RideProgressSheet` matching the uploaded mockup (drag handle, hero km completed, linear route progress bar + `%` when planned route exists, 3-column average speed / moving time / km remaining strip, contextual `"Send <Name> a wave"` pill button, and circular Pause/Resume button) in `apps/mobile/lib/widgets/ride_progress_sheet.dart`
- [X] T032 [US4] Wire `RideProgressSheet`, 1-second local moving-time ticker, Pause/Resume invocation, and Wave + cooldown visual feedback into `apps/mobile/lib/screens/live_ride_screen.dart`
- [X] T033 [US4] Display subtle peer `Paused` indicator on map markers/callouts and non-intrusive incoming `WaveReceived` toast banner in `apps/mobile/lib/widgets/ride_map_view.dart` and `apps/mobile/lib/screens/live_ride_screen.dart`

**Checkpoint**: Live progress sheet, pause/resume, and one-tap peer wave work independently and match the uploaded mockup.

---

## Phase 7: User Story 5 — Low-Distraction Split Alerts, Regroup Prompts & External Navigation Handoff (Priority: P2)

**Goal**: Keep riders safe and eyes-up with battery-friendly iOS/Android background location tracking for 2–3 hour rides, concise debounced local notifications while locked/backgrounded, leader regroup suggestions on confirmed splits, and one-tap `"Rejoin Group"` handoff to Apple Maps (iOS) or Google Maps (Android).

**Independent Test**: Background or lock one rider's phone during a simulated split and verify continued location pings, debounced local alert delivery, leader regroup prompt display, and one-tap external Maps launch on iOS and Android.

### Implementation for User Story 5

- [X] T034 [P] [US5] Upgrade `LocationService` to platform-specific `AppleSettings` (`allowBackgroundLocationUpdates: true`, `pauseLocationUpdatesAutomatically: false`, `distanceFilter: 15`, `LocationAccuracy.high`) and `AndroidSettings` (`ForegroundNotificationConfig`, `distanceFilter: 15`) in `apps/mobile/lib/services/location_service.dart`
- [X] T035 [P] [US5] Implement `NotificationService` using `flutter_local_notifications` for concise, debounced background/foreground eyes-up alerts (split, lost contact, rejoin, wave, need help) in `apps/mobile/lib/services/notification_service.dart`
- [X] T036 [US5] Wire leader regroup suggestion banner and contextual `"Rejoin Group"` handoff launching Apple Maps on iOS and Google Maps on Android via `url_launcher` in `apps/mobile/lib/screens/live_ride_screen.dart` and `apps/mobile/lib/widgets/ride_progress_sheet.dart`
- [X] T037 [US5] Connect `RideRealtimeService` alert/wave/emergency handlers to `NotificationService` for background and foreground alert delivery in `apps/mobile/lib/services/ride_realtime_service.dart`

**Checkpoint**: Background tracking, eyes-up local alerts, regroup suggestions, and cross-platform external Maps handoff work reliably.

---

## Phase 8: User Story 6 — Peer Assistance Signal, Non-Emergency Safeguards & Private Post-Ride Summary (Priority: P3)

**Goal**: Provide a clear peer assistance workflow (`Stopped`, `Low Fuel`, `Need Help`) with mandatory non-emergency disclaimers and a direct native emergency-call button, plus a private post-ride summary capturing distance, duration, stops, attendance, and key events.

**Independent Test**: Trigger `Need Help` on one device, confirm immediate peer highlight/alert + non-emergency disclaimer and native dialer button on requester's screen, then end the ride and verify private timeline events (`Split`, `ContactLost`, `Regroup`, `Emergency`) render for participants only.

### Implementation for User Story 6

- [X] T038 [P] [US6] Build `NeedHelpSheet` with quick status toggles (`Stopped`, `Low Fuel`, `Need Help`), prominent non-emergency disclaimer ("not a replacement for official emergency services"), and native emergency dialer button (`tel:911` via `url_launcher`) in `apps/mobile/lib/widgets/need_help_sheet.dart`
- [X] T039 [US6] Wire `NeedHelpSheet` trigger and high-visibility peer help marker/banner with Acknowledge and Resolve actions into `apps/mobile/lib/screens/live_ride_screen.dart`
- [X] T040 [US6] Include `ContactLost`, `Split`, `Regroup`, and `Emergency` events in timeline generation in `src/GroupRide.Api/Endpoints/RideEndpoints.cs` and render them in the private summary view in `apps/mobile/lib/screens/timeline_screen.dart`

**Checkpoint**: All 6 user stories are independently implemented and testable.

---

## Phase 9: Polish, Automated Verification & Field-Ride Validation

**Purpose**: Automated backend/mobile test coverage, field checklist alignment, and end-to-end verification against `quickstart.md`.

- [X] T041 [P] Add xUnit unit tests for `RouteProjector` and `PackCohesionEvaluator` (Green/Yellow/Red thresholds, 45 s split debounce, 30 s off-route debounce, 30 s/60 s staleness transitions, unplanned-ride fallback) in `tests/GroupRide.Cohesion.Tests/RouteProjectorTests.cs` and `tests/GroupRide.Cohesion.Tests/PackCohesionEvaluatorTests.cs`
- [X] T042 [P] Add Flutter widget tests for `RideProgressSheet`, `PeerCalloutChip` priority ordering, and `NeedHelpSheet` non-emergency disclaimer in `apps/mobile/test/widget_test.dart`
- [X] T043 Update multi-device field validation checklist to include pack-ribbon states, dead-zone `"Last seen"`, pause/wave, external Maps handoff, non-emergency safeguards, and 2–3 hour battery/thermal checks in `docs/FIELD_CHECKLIST.md`
- [X] T044 Run full automated test suites (`dotnet test tests/GroupRide.Cohesion.Tests` and `cd apps/mobile && flutter test`) and execute end-to-end validation scenarios in `specs/001-pack-ribbon-companion/quickstart.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Phase 1 (Setup)**: No dependencies — MUST resolve the 6 conflicted working-tree files first.
- **Phase 2 (Foundational)**: Depends on Phase 1 completion — BLOCKS all user stories (`US1`–`US6`).
- **Phase 3 (US1 — P1 MVP)** & **Phase 4 (US2 — P1)**: Both depend on Phase 2. US2 builds directly on US1's `PackCohesionEvaluator` and `RideMapView` / `PeerCalloutChip`, so execute US1 → US2 sequentially (or split backend `StalenessMonitorService` + mobile `LocationService` in parallel).
- **Phase 5 (US3 — P2)**, **Phase 6 (US4 — P2)**, **Phase 7 (US5 — P2)**, **Phase 8 (US6 — P3)**: All depend on Phase 2 (and UI integration points in `LiveRideScreen` from US1); independent backend & widget tasks across US3–US6 can run in parallel.
- **Phase 9 (Polish)**: Depends on all desired user stories being complete.

### User Story Dependencies

- **US1 (P1)**: Starts immediately after Phase 2 — zero dependency on other stories.
- **US2 (P1)**: Integrates staleness into US1's `PackCohesionEvaluator`, `RideMapView`, and `PeerCalloutChip`.
- **US3 (P2)**: Independent backend endpoints (`RideEndpoints.cs`) and lobby/create flows; hooks into `LiveRideScreen` leave/end lifecycle.
- **US4 (P2)**: Independent `WaveCooldownTracker` and `RideProgressSheet` widget; integrates into `RideHub.cs` and `LiveRideScreen`.
- **US5 (P2)**: Independent `LocationService` and `NotificationService`; integrates alerts/rejoin into `RideRealtimeService` and `LiveRideScreen`.
- **US6 (P3)**: Independent `NeedHelpSheet` widget and `TimelineScreen`; integrates trigger/banner into `LiveRideScreen`.

### Parallel Examples

```bash
# Phase 1 — Resolve backend and mobile conflicts + add notification dependency in parallel:
Task: "T001 Resolve git merge conflict markers in GoogleMapsProvider.cs and LocalMapProvider.cs"
Task: "T002 [P] Resolve git merge conflict markers in mobile files"
Task: "T003 [P] Add flutter_local_notifications dependency and platform config"

# Phase 2 — Domain enums, entities, DTOs, and mobile models in parallel:
Task: "T005 [P] Extend RiderStatus and AlertType enums"
Task: "T006 [P] Extend Ride and RideMember entities"
Task: "T008 [P] Extend REST and SignalR DTOs in src/GroupRide.Api/Dtos/Dtos.cs"
Task: "T009 [P] Add Flutter models in apps/mobile/lib/models/models.dart"

# Phase 3 (US1) — Pure cohesion math and mobile map widgets in parallel:
Task: "T011 [P] [US1] Implement RouteProjector in src/GroupRide.Cohesion/RouteProjector.cs"
Task: "T012 [P] [US1] Add PackCohesionSnapshot & RiderCohesionStatus in src/GroupRide.Cohesion/Models.cs"
Task: "T015 [P] [US1] Configure minimalist light map style in apps/mobile/lib/widgets/app_map_style.dart"
Task: "T016 [P] [US1] Build PeerCalloutChip in apps/mobile/lib/widgets/peer_callout_chip.dart"

# Phase 6 (US4) — Backend cooldown tracker and bottom progress sheet in parallel:
Task: "T029 [P] [US4] Implement WaveCooldownTracker in src/GroupRide.Api/Services/WaveCooldownTracker.cs"
Task: "T031 [P] [US4] Build collapsible RideProgressSheet in apps/mobile/lib/widgets/ride_progress_sheet.dart"
```

---

## Implementation Strategy

### MVP First (P1 Core: US1 + US2)
1. Complete **Phase 1: Setup** (resolve git conflicts + build baseline).
2. Complete **Phase 2: Foundational** (entities, migration, DTOs, models, SignalR plumbing).
3. Complete **Phase 3: User Story 1** (Pack-Ribbon route map + peer ahead/behind callouts) → **STOP & DEMO** with `DemoRideSimulator`.
4. Complete **Phase 4: User Story 2** (Honest dead-zone staleness & `"Last seen"` recovery) → **STOP & TEST** with Airplane Mode.

### Incremental Delivery
5. Add **Phase 5 (US3)** for frictionless mixed-device setup, consent, and privacy-scoped leave/end.
6. Add **Phase 6 (US4)** for the mockup bottom ride-progress sheet, Pause/Resume, and one-tap Wave.
7. Add **Phase 7 (US5)** for 2–3 hour background GPS resilience, eyes-up local alerts, regroup prompts, and Apple/Google Maps rejoin handoff.
8. Add **Phase 8 (US6)** for Need Help non-emergency safeguards and private post-ride summary.
9. Finish with **Phase 9 (Polish)** automated tests and real 3–8 rider field validation (`docs/FIELD_CHECKLIST.md`).

## Notes

- `[P]` tasks touch distinct files with no unmet dependencies and can execute concurrently.
- `[US1]`–`[US6]` map directly to User Stories 1–6 in `specs/001-pack-ribbon-companion/spec.md`.
- Every constrained field from `data-model.md` is explicitly cited in its implementing task rather than duplicated inline.
- Validate each phase checkpoint before proceeding so every increment remains runnable and testable.


---

## Phase 10: Convergence

- [X] T045 Make `RecipientsJson` column migration idempotent (`ADD COLUMN IF NOT EXISTS` / `DROP COLUMN IF EXISTS`) in `src/GroupRide.Infrastructure/Data/Migrations/20261206051221_PackRibbonCompanion.cs` and verify `dotnet run --project src/GroupRide.Api` starts cleanly against the existing PostgreSQL database per T007 / plan: PostgreSQL EF Core migration (contradicts)
- [X] T046 Wire `EmergencyAcknowledged` and `EmergencyResolved` listeners plus `acknowledgeEmergency` and `resolveEmergency` methods in `apps/mobile/lib/services/ride_realtime_service.dart`, and add Acknowledge and Resolve buttons to the active emergency banner in `apps/mobile/lib/screens/live_ride_screen.dart` per T039 / US6/AC1 (partial)
- [X] T047 Add xUnit unit tests covering lateral off-route deviation (>150 m for >=30 s), Red-to-Green rejoin transition (`BecameJoined`), and 30-second per-recipient `WaveCooldownTracker` throttling in `tests/GroupRide.Cohesion.Tests/PackCohesionEvaluatorTests.cs` per T041 / FR-004 / FR-005 / FR-020 (partial)
- [X] T048 Wire `fallbackUrl: osmFallbackUrl` on `TileLayer` in `apps/mobile/lib/widgets/app_map_style.dart` so OpenStreetMap fallback tiles load if CartoDB tiles fail per T015 / FR-003 (partial)
- [X] T049 Fix null-forgiving operator precedence `(await LoadRide(db, id))!` on lines 239, 283, and 284 of `src/GroupRide.Api/Endpoints/RideEndpoints.cs` to clear all `CS8604` build warnings per T024 / plan: GroupRide.Api build cleanliness (partial)

---

## Phase 11: Convergence

- [X] T050 Remove the two duplicate `_ensureConsentAccepted()` methods from `_CountdownCard` and `_InfoRow` in `apps/mobile/lib/screens/ride_lobby_screen.dart` so all `undefined_identifier` (`mounted`/`context`) compile errors are resolved per T028 / FR-013 / plan: Flutter iOS/Android build (contradicts)
- [X] T051 Remove the duplicate `_StopDraft` class declaration (lines 29–36) in `apps/mobile/lib/screens/create_ride_screen.dart` and verify full `flutter analyze` (0 errors, 0 warnings), `flutter test`, and iOS simulator compilation succeed per T027 / FR-001 / plan: Flutter iOS/Android build (contradicts)
