# Quickstart & Validation Guide: GroupRide Pack-Ribbon Companion

**Feature**: `001-pack-ribbon-companion` | **Date**: 2026-12-05

## 1. Prerequisites & Local Setup

1. Ensure git working-tree conflicts are resolved and PostgreSQL 16 is running:
   ```bash
   ./scripts/start-local.sh
   ```
   Verify API health:
   ```bash
   curl http://127.0.0.1:5080/health
   ```
2. Run automated backend & mobile tests:
   ```bash
   dotnet test tests/GroupRide.Cohesion.Tests
   cd apps/mobile && flutter test
   ```
3. Launch mobile client (iOS Simulator via macOS provenance workaround, or Android emulator / physical device on LAN):
   ```bash
   ./scripts/run-mobile.sh
   ```
   For physical devices on the same Wi-Fi LAN, pass `--dart-define=API_BASE=http://<mac-lan-ip>:5080`.

## 2. End-to-End Validation Scenarios

### Scenario A — Pack-Ribbon Visual States & Peer Callouts (US1, SC-002, SC-004)
1. Sign in with demo accounts (`leader@groupride.local`, `sweep@groupride.local`, `rider1@groupride.local`) and start a planned ride with a route polyline (or run the live demo simulator).
2. **Expected**:
   - Minimalist light map displays floating header chip (`<Ride Name>` + `• Live ride · N friends`), back button, and recenter control.
   - Completed route renders solid, remaining route renders dashed to the finish flag.
   - Pack span between trailing and leading riders highlights **Green** when spread ≤250 m, **Yellow** at 250–500 m, and **Red** when a rider falls >500 m for ≥45 s or deviates >150 m off-route for ≥30 s.
   - Prioritized peer callout displays relative distance (e.g., `"Mia · 3.2 km ahead"`) without overlapping labels; tapping another dot shows its callout.

### Scenario B — Honest Cellular Dead-Zone & Stale Recovery (US2, SC-003)
1. During an active multi-device ride, enable Airplane Mode on one rider's phone.
2. **Expected**:
   - Disconnected phone immediately shows an offline banner and increments its local buffer count.
   - Peer maps shift the rider to **Stale** (Yellow) after 30 s and **Offline** (Red) after 60 s with a timestamped last-known marker (`"Last seen 1m ago"`).
   - Disabling Airplane Mode flushes buffered points and restores **Live** status within 30 s.

### Scenario C — Ride Progress Sheet, Pause/Resume & Wave Cooldown (US4, SC-007)
1. While moving on an active ride, inspect the collapsible bottom progress sheet.
2. **Expected**:
   - Displays hero km completed, linear progress bar (`X of Y km` + `%`), average speed (`km/h`), moving time (`MM:SS`), and km remaining.
   - Tapping the circular **Pause** button pauses moving time and marks the rider as `Paused` for peers; tapping **Resume** resumes tracking.
   - Tapping **Send `<Name>` a wave** delivers a brief wave cue to the target peer and enters a 30 s cooldown to prevent spam.

### Scenario D — Background Split Alert, Regroup & External Maps Handoff (US5, SC-002, SC-005)
1. Lock one rider's screen (or background the app) while another rider triggers a >500 m / 45 s split.
2. **Expected**:
   - Locked/backgrounded phone continues sending pings and receives a debounced local notification alert.
   - Leader sees a regroup suggestion along the route.
   - Separated rider taps **Rejoin Group** → launches Apple Maps (iOS) or Google Maps (Android) targeting the regroup point / pack centroid.

### Scenario E — Need Help Non-Emergency Safeguards, Privacy & End Ride (US3, US6, SC-001)
1. Tap **Need Help** on one phone.
2. **Expected**:
   - Peers immediately see a high-visibility alert and map marker.
   - Requester sees a clear non-emergency disclaimer ("Not a replacement for 911") with a direct button to open the native emergency dialer.
3. End the ride as Leader (or as Sweep when Leader is offline).
4. **Expected**:
   - Location tracking stops immediately on all devices (`FR-013`).
   - Private post-ride timeline displays distance, duration, stops, attendance, and events; unauthorized users receive `403 Forbidden`.

## 3. Field Ride Readiness Checklist
Run a real 3–8 rider mixed iOS/Android outdoor test ride (2–3 hours) checking `docs/FIELD_CHECKLIST.md` plus:
- 100% invite join in <2 minutes (`SC-001`)
- Single-glance readability of ribbon + progress sheet (`SC-004`)
- Battery draw and zero thermal shutdowns / OS background kills (`SC-005`)
- Repeat ride willingness vs. Find My / WhatsApp / corner-man (`SC-006`)
