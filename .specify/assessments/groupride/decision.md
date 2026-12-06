# Decision: GroupRide Pack-Ribbon Companion

- **Slug**: groupride
- **Decided**: 2026-12-05
- **Verdict**: go
- **Artifacts reviewed**: intake.md, research.md, problem.md, concept.md

## Scorecard

| Criterion | Rating | Justification |
|-----------|--------|---------------|
| Problem validity | strong | Firsthand pain experienced by the project owner during casual 3–8 rider motorcycle group rides and corroborated by broader motorcycle community reports (`research.md`, `problem.md`). |
| Evidence strength | adequate | Market, OS-share, radio-physics, and Apple Guideline 5.1.5 constraints are well-cited (`research.md`), and the target user/utility scope is firsthand (owner's own riding group); remains `adequate` rather than `strong` until a real multi-device field ride validates repeat adoption. |
| Value vs. inaction | adequate | Evolving the existing `v1.0.0-pre` prototype for a personal/local-group utility is a low-cost bet that solves firsthand mixed-OS group-cohesion pain better than Apple Find My, WhatsApp, or manual mirror-checking (`problem.md`). |
| Feasibility / appetite | strong | Option A (*Pack-Ribbon Companion*) fits cleanly inside a `small` appetite (days to ~2 weeks) by building on the existing cross-platform Flutter + ASP.NET Core `v1.0.0-pre` codebase and cutting heavy rabbit holes (`concept.md`). |
| Strategic fit | adequate | Fully aligned with the owner's clarified goal (personal/local riding-group utility first, evolving the existing cross-platform repo, optional free App Store release only after field validation); note that `.specify/memory/constitution.md` is still an unfilled template. |
| Risk posture | adequate | Previously blocking risks are credibly mitigated by scope: staying cross-platform avoids mixed-OS exclusion; excluding full turn-by-turn nav and phone-only highway mesh removes battery/licensing/physics traps; personal utility first eliminates EatSleepRIDE-style commercial risk; non-emergency boundaries respect Apple Guideline 5.1.5. Remaining risks (field adoption, threshold tuning, 2–3 hour battery/background stability) are explicit field-test gates. |

## Verdict & Rationale

**Verdict: `go`.** All four blockers from the prior `needs-clarification` review have been resolved in `problem.md` and `concept.md`. With the goal clearly bounded as a personal/local-group utility for casual 3–8 rider motorcycle groups evolving the existing cross-platform `v1.0.0-pre` codebase, every scorecard criterion now sits at `adequate` or `strong`. Option A (*Pack-Ribbon Companion*) delivers the signature green/yellow/red route-corridor pack-span experience and honest timestamped last-known dead-zone status within a `small` appetite, creating a fast, low-risk path to field-validate real group retention before considering a free public App Store release or larger capabilities.

## If go — Handoff to `/speckit-specify`

- **Problem**: During casual 3–8 rider motorcycle group rides, leaders, sweeps, and trailing riders lose real-time awareness of whether the pack is intact, when someone falls behind or misses a turn, and where a separated rider was last located—especially across traffic splits, winding roads, and intermittent rural cellular coverage—while existing tools fracture mixed iOS/Android groups or add paywalls, social bloat, and unsafe screen demands.
- **Chosen approach**: **Option A — Pack-Ribbon Companion** (`small` appetite, evolving the existing cross-platform Flutter + ASP.NET Core `v1.0.0-pre` repository, iOS-first and Android-ready).
- **In scope / out of scope**:
  - *In scope*: Glanceable route-corridor map showing the active pack as a color-coded line along the planned route with rider dots (**green** healthy, **yellow** warning stretch, **red** separated/unreachable with timestamped **last known location**); low-friction link/QR ride join for mixed iOS/Android groups; ride-scoped location privacy; low-distraction split/regroup alerts; handoff to Apple Maps / Google Maps for turn-by-turn directions; explicit stale/last-known status in cellular dead zones; non-emergency disclaimers compliant with Apple Guideline 5.1.5; multi-device field validation (`docs/FIELD_CHECKLIST.md`).
  - *Out of scope*: Commercial monetization/subscriptions; built-in turn-by-turn offline navigation or curvy-route planning; certified emergency/911 dispatch; social feeds or public ride profiles; phone-only Bluetooth/Wi-Fi mesh for multi-hundred-meter highway tracking; external RF/LoRa/VHF hardware; native iOS-only rewrite; Apple CarPlay integration; cycling workflows/head-unit integrations in this phase.
- **Success metrics**: 100% mixed iOS/Android participation in a 3–8 rider field-test ride; ~1-minute split-detection latency with last known location; rider-confirmed eyes-up glanceability; honest live vs. stale/last-known transitions across cell drops with zero silent freezes or OS background kills; 2–3 hour battery/thermal survivability; repeat preference by the author's riding group over Find My / WhatsApp / corner-man-only.
- **Carried-forward open questions**:
  - [NEEDS CLARIFICATION: What concrete distance/time thresholds should define green (healthy), yellow (warning stretch), and red (left behind / lost contact)—including how to distinguish a rider who turns off-route from one lagging behind on-route?]
  - [NEEDS CLARIFICATION: What do real multi-device field rides with the author's 3–8 rider group (`docs/FIELD_CHECKLIST.md`) show about whole-group participation, battery/thermal behavior, and repeat usefulness before deciding on any free public App Store release?]
