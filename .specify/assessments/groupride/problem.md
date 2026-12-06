# Problem Definition: Maintaining Pack Cohesion for Casual Motorcycle Group Rides

- **Slug**: groupride
- **Created**: 2026-12-05
- **Inputs used**: intake.md, research.md, user clarification (2026-12-05)

## Problem Statement

During casual 3–8 rider motorcycle group rides, ride leaders, sweeps, and trailing riders frequently lose real-time awareness of whether the pack is intact, when someone falls behind or misses a turn, and where a separated rider was last located—especially across traffic splits, winding roads, and intermittent rural cellular coverage. Existing options fail mixed iOS/Android groups through platform exclusion, paywalls, social-network bloat, silent dead-zone freezes, or unsafe screen demands, leaving riders with stressful and time-wasting splits.

## Affected Users & Stakeholders

- **Users — Casual motorcycle group ride leaders (3–8 riders)**: Experienced firsthand by the project owner; responsible for pacing the group, recognizing pack stretch early, and deciding when and where to regroup (`intake.md`, `research.md`, user clarification).
- **Users — Casual motorcycle group participants & sweeps (mixed iOS and Android)**: Risk separation at traffic lights, turns, or stops; need whole-group participation without OS exclusion, paywalls, or distracting phone interaction (`intake.md`, `research.md`, user clarification).
- **Users — Cycling group riders (deferred future audience)**: Explicitly deferred until motorcycle group rides are field-validated (`intake.md`, `research.md`, user clarification).
- **Stakeholders — Project owner / author**: Personal rider experiencing the problem firsthand; owns scope, evolution of the existing cross-platform `v1.0.0-pre` repository, field validation with their riding group, and any future free App Store release (`research.md`, user clarification).
- **Stakeholders — Platform gatekeepers (Apple App Store / Google Play review, if later released publicly)**: Enforce background-location, privacy, and non-emergency compliance rules (`research.md`, user clarification).

## Goals

- Give casual 3–8 rider motorcycle groups immediate, low-distraction awareness of whether the pack is cohesive, stretching apart, or missing a rider while underway.
- Surface timely awareness of a separated or unreachable rider's timestamped last known position so the group can respond and regroup safely rather than discovering a missing rider miles later.
- Enable whole-group participation across mixed iOS and Android devices with minimal pre-ride friction and zero subscription paywalls, building on the existing cross-platform repository baseline.
- Coexist cleanly with riders' preferred turn-by-turn navigation tools rather than trying to replace them.
- Behave honestly and predictably in cellular dead zones by clearly surfacing stale/last-known contact time rather than silently displaying frozen positions as live.
- Protect rider location privacy through ride-scoped participation without exposing home or motorcycle-storage addresses.
- Validate real-world usefulness on an actual multi-device ride with the author's riding group before deciding on any broader public release.

## Non-Goals

- Commercial monetization or consumer subscription competition against $40–$80/yr motorcycle navigation suites (personal/local-group utility first; any later public App Store release would be free).
- Built-in turn-by-turn navigation or full offline navigation replacement (riders continue using Apple Maps, Google Maps, or their preferred nav tool for turn-by-turn guidance).
- Continuous multi-kilometer live tracking in complete cellular dead zones or dedicated off-grid RF/LoRa/VHF hardware integration (timestamped last-known location is the v1 boundary).
- Acting as a certified or primary emergency-response / 911 dispatch service (prohibited over standard location APIs under Apple Guideline 5.1.5).
- Social-network features (public feeds, follower graphs, or default-public ride logs).
- Rebuilding from scratch as native iOS-only (staying on the cross-platform path so mixed iOS/Android groups are not fractured).
- Cycling-specific workflows or bike-computer head-unit integrations (Garmin Edge, Wahoo, Hammerhead) in this phase.

## Success Metrics

- **Whole-group participation rate**: 100% of riders in a 3–8 rider field-test group (across iOS and Android) join and stay visible for the duration of the ride (baseline: unknown — field test planned).
- **Split-detection latency**: Group becomes aware of a separated or unreachable rider (with last known location) within roughly one minute rather than miles later (baseline: unknown — manual mirror-checking or corner-man waiting).
- **Eyes-up glanceability (qualitative)**: Field-test riders report being able to tell pack health (intact vs. stretching vs. split) in a brief glance or eyes-up cue without unsafe phone handling while moving (baseline: unknown).
- **Connectivity honesty & session reliability**: Active rides accurately distinguish live vs. timestamped stale/last-known status across rural cell drops without silent freezes or OS background suspension (baseline: unknown).
- **Battery & thermal survivability**: Completes a 2–3 hour outdoor group ride without thermal shutdowns or prohibitive battery drain (baseline: unknown; incumbent full-nav apps frequently draw 30–60%+/hr).
- **Repeat group retention**: The author's riding group chooses to use it again on subsequent rides rather than reverting to Apple Find My, WhatsApp, or corner-man-only protocols (baseline: unknown).

## Cost of Inaction

If nothing is done, the author's casual riding group continues coping through manual mirror-checking, corner-man waiting, or general-purpose location sharing (Apple Find My, WhatsApp Live Location) that lacks pack-cohesion awareness and fractures across mixed iOS/Android groups. Because the primary objective is a personal/local-group utility evolving the existing `v1.0.0-pre` prototype rather than a commercial venture competing with paid navigation suites, the cost of validating a focused v1 is low, whereas inaction leaves the firsthand riding pain unresolved and the existing codebase unused.

## Open Questions

- [NEEDS CLARIFICATION: What concrete distance/time thresholds should define a healthy group, a warning stretch, and a left-behind separation—including how to distinguish a rider who turns off-route from one lagging behind on-route?]
- [NEEDS CLARIFICATION: What does an actual multi-device field ride with the author's 3–8 rider group (e.g., completing `docs/FIELD_CHECKLIST.md`) show about whole-group participation, battery/thermal behavior, and repeat usefulness over Find My / WhatsApp / corner-man?]
