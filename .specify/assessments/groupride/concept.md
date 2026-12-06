# Concept: GroupRide Pack-Cohesion Experience

- **Slug**: groupride
- **Created**: 2026-12-05
- **Recommended option**: Option A — Pack-Ribbon Companion

## Options

### Option A — Pack-Ribbon Companion (Smallest Thing That Could Work)
- **Sketch**: Evolve the existing cross-platform `v1.0.0-pre` app (iOS-first, Android-ready for mixed 3–8 rider groups) around one signature, glanceable live-ride screen: a corridor map of the planned ride where the active group is highlighted as a color-coded line along the route with individual riders as dots—**green** when pack spacing is healthy, **yellow** when the pack stretches into warning distance, and **red** with a timestamped **last known location** when a rider falls behind, turns off-route, or drops out of cellular contact. Riders join a temporary, privacy-scoped ride via a link or QR code with zero subscription paywall, receive low-distraction split/regroup alerts, and hand off turn-by-turn directions to Apple Maps / Google Maps rather than replacing their navigation app. Built as a personal/local-group utility first, validated through a real multi-device group ride before considering any free public App Store release.
- **Appetite**: small (days to ~2 weeks, building directly on the existing cross-platform `v1.0.0-pre` prototype rather than rewriting from scratch).
- **Trade-offs**:
  - *Wins*: Directly satisfies every clarified goal in `problem.md`—glanceable green/yellow/red pack-span status, mixed iOS/Android whole-group participation, honest stale/last-known dead-zone behavior, no paywall or social bloat, lower battery/thermal load than full navigation suites, and fast path to field-testing with the author's own riding group.
  - *Sacrifices & risks*: Riders still use Apple Maps / Google Maps (or another tool) for turn-by-turn guidance; once a separated rider enters a cellular dead zone, the group only sees their last known location and time since contact rather than live updates; still requires field proof that riders prefer launching it over Find My / WhatsApp / corner-man-only protocols.
- **Rabbit holes**: Expanding into built-in turn-by-turn offline navigation; attempting phone-only Bluetooth/Wi-Fi mesh to track separated riders across multi-hundred-meter highway gaps (ruled out by radio physics in `research.md`); premature Apple CarPlay custom overlays; adding social feeds, monetization, or cycling head-unit support before motorcycle rides are validated.

### Option B — All-in-One Offline Navigation & Off-Grid Pack Map
- **Sketch**: Replace riders' primary navigation app with a full motorcycle navigation and group-status suite: pre-downloaded offline maps and turn-by-turn voice/visual guidance with the green/yellow/red pack-span corridor rendered directly on the navigation view, Apple CarPlay display integration, and optional pairing with external sub-GHz LoRa hardware (e.g., Meshtastic) for continuous multi-kilometer off-grid tracking.
- **Appetite**: large (months — high uncertainty due to offline map licensing, Apple CarPlay navigation entitlement approval, and external radio hardware integration).
- **Trade-offs**:
  - *Wins*: Combines turn-by-turn navigation and pack status on one screen and enables true multi-kilometer tracking in cellular dead zones for riders carrying LoRa nodes.
  - *Sacrifices & risks*: Violates the clarified non-goals in `problem.md` (navigation replacement and external RF hardware); introduces recurring map/routing costs, CarPlay entitlement delays, per-rider hardware cost/charging friction, and higher phone thermal/battery load before basic companion demand is field-validated.
- **Rabbit holes**: Curvy-road routing engines, GPX editors, CarPlay template approval cycles, cross-OS BLE/Wi-Fi Aware mesh edge cases, and multi-vendor LoRa hardware support.

### Option C — Do Nothing / Adopt Existing Tools Instead of Building
- **Sketch**: Archive the existing `v1.0.0-pre` prototype and rely solely on existing tools for the author's casual 3–8 rider group: Apple Find My / WhatsApp Live Location paired with the Lead/Sweep/Corner-man protocol for road rides, or paid apps (REVER Pro / Detecht / Scenic) or off-the-shelf hardware (Garmin Group Ride Radio / Meshtastic) where needed.
- **Appetite**: small (days to standardize a group routine; zero software maintenance).
- **Trade-offs**:
  - *Wins*: Zero engineering, hosting, or App Store compliance effort.
  - *Sacrifices & risks*: Leaves the firsthand group-cohesion problem unresolved across mixed iOS/Android riders, gives up the glanceable green/yellow/red pack-ribbon model, and discards the existing `v1.0.0-pre` codebase without a single field test.
- **Rabbit holes**: Cycling through third-party apps with paywalls or OS walls that only half the group adopts.

## Recommendation

Recommend **Option A — Pack-Ribbon Companion**.

Tied to the clarified `problem.md` goals and success metrics:
- **Exact scope & strategic fit**: Matches every owner-confirmed boundary—casual 3–8 rider motorcycle groups, personal/local-group utility first, evolving the existing cross-platform `v1.0.0-pre` codebase for mixed iOS/Android participation, companion handoff to Apple/Google Maps, and honest timestamped last-known status in dead zones.
- **Direct impact on core metrics**: Directly targets 100% mixed-OS group participation, ~1-minute split-detection latency, eyes-up glanceability via the green/yellow/red route span, honest connectivity states, and 2–3 hour battery/thermal survivability.
- **Disciplined small appetite**: Reusing the existing prototype keeps the investment `small` so the author can field-test with their own riding group (`docs/FIELD_CHECKLIST.md`) and measure repeat group retention before deciding whether to release freely on the App Store, expand scope later, or stop.

## Out of Scope (for the recommended option)

- Commercial monetization, subscriptions, or consumer growth marketing (personal/local-group utility first; any future public release would be free).
- Built-in turn-by-turn navigation, curvy-route planning, or full offline map-tile distribution.
- Certified or primary emergency-response / 911 dispatch functionality (Apple Guideline 5.1.5).
- Social networking features: public feeds, follower graphs, or persistent location sharing outside active rides.
- Phone-only Bluetooth/Wi-Fi mesh networking for multi-hundred-meter highway separation tracking, and external RF/LoRa/VHF hardware integration.
- Native iOS-only rewrite (staying cross-platform so Android riders in mixed groups are included).
- Apple CarPlay display integration in v1.
- Cycling-specific workflows or dedicated bike-computer head-unit integrations (Garmin Edge, Wahoo, Hammerhead) until motorcycle rides are field-validated.

## Assumptions to Validate

- **Field-test adoption & repeat retention**: The author's 3–8 rider group (across iOS and Android) will reliably join via link/QR and prefer running the companion on subsequent rides over Apple Find My, WhatsApp, or corner-man-only protocols.
- **Pack-ribbon glanceability**: Highlighting group span as a green/yellow/red corridor along the planned route with member dots and timestamped last-known markers is noticeably faster to read at a glance than standard map pins.
- **Threshold & off-route tuning**: Practical green/yellow/red distance/time thresholds—and clear distinction between lagging on-route vs. missing a turn off-route—can be tuned without generating alert fatigue.
- **Battery, thermal, and background reliability**: Running the companion in background or on a mount sustains a 2–3 hour outdoor ride without iOS/Android background location kills or thermal shutdowns.
