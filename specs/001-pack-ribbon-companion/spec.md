# Feature Specification: GroupRide Pack-Ribbon Companion

**Feature Branch**: `001-pack-ribbon-companion`

**Created**: 2026-12-05

**Status**: Draft

**Input**: User description: "use the handoff summary in .specify/assessments/groupride/decision.md to specify the approved groupride app concept" (updated with uploaded live-ride UI mockup)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Live Pack-Ribbon Route Map, Peer Callouts & Glanceable Cohesion Status (Priority: P1)

During a casual motorcycle group ride of 3–8 riders along a planned route, each rider views a clean, minimalist live route map showing a floating header chip (ride title, live indicator dot, and active friend count), quick back and recenter controls, distinct start and finish markers, a solid completed route segment transitioning into a dashed remaining route ahead, and the active group highlighted as a color-coded pack ribbon spanning along the route from the leading rider to the trailing rider. Individual participants appear as distinct rider dots/avatars (identifying Leader, Sweep, and Rider roles) with concise ahead/behind distance callouts (for example, `"Mia · 3.2 km ahead"`). The pack ribbon stays **green** when all riders are within healthy spacing, turns **yellow** as an early warning when the group stretches, and turns **red** when any rider falls behind or leaves the route.

**Why this priority**: This glanceable pack-ribbon and peer-distance map is the core differentiator of the product and directly solves the primary pain point of losing awareness of group cohesion while riding.

**Independent Test**: Can be fully tested with 3–8 riders (or simulated riders) moving along a planned route by verifying the minimalist map header and recenter controls, completed vs. dashed remaining route display, peer ahead/behind distance callouts, green intact ribbon, yellow stretch warning, red separation state, and automatic return to green when regrouped.

**Acceptance Scenarios**:

1. **Given** an active ride with 3–8 riders all traveling along the planned route within healthy spacing (≤250 m along the route) with live location updates, **When** any rider views the live ride map, **Then** they see the ride title and active friend count, completed vs. dashed remaining route with start/finish markers, the pack span highlighted in **green**, distinct dots for Leader, Sweep, and Riders, and accurate relative ahead/behind distance callouts for peers.
2. **Given** an active ride in the green state, **When** spacing between the pack and a trailing rider stretches into warning range (250–500 m along the route), **Then** the highlighted pack ribbon transitions to **yellow** so the leader and group can ease pace before a full split occurs.
3. **Given** an active ride, **When** a rider falls beyond the separation threshold (>500 m along the route for at least 45 seconds) or deviates off the planned route (>150 m laterally off-route for at least 30 seconds), **Then** the pack ribbon turns **red** and prioritizes a clear callout highlighting the separated rider's dot, distance, and status on the map.
4. **Given** an active ride in the red separated state, **When** the separated rider closes back onto the route within healthy spacing, **Then** the pack ribbon automatically returns to **green** (or **yellow** while still in warning range) and clears the active separation indicator.
5. **Given** a rider has panned or zoomed the map away from the group, **When** they tap the recenter control, **Then** the map smoothly reframes on the active pack or rider position.

---

### User Story 2 - Honest Cellular Dead-Zone & Stale-Contact Handling (Priority: P1)

When one or more riders pass through a rural cellular dead zone or experience temporary signal loss during a ride, the app never presents frozen coordinates as live. Instead, peers immediately see when a rider's updates go stale, transition to a red unreachable state showing the rider's **last known location** and **elapsed time since last contact** on their callout, while the disconnected rider's own device displays a clear offline indicator and records their trail locally until connectivity returns.

**Why this priority**: Rural and winding motorcycle routes frequently have intermittent cellular coverage; silently displaying stale locations as green creates false confidence at the exact moments when a missed turn or roadside stop matters most.

**Independent Test**: Can be tested during an active multi-rider ride by disabling cellular connectivity on one rider's device and verifying the stale warning transition, red unreachable state with timestamped last-known marker and callout on peer devices, offline banner and local buffering on the disconnected device, and automatic recovery upon reconnecting.

**Acceptance Scenarios**:

1. **Given** an active ride with live updates, **When** a rider stops sending location updates for 30–60 seconds, **Then** peer maps display a stale-contact indicator with time since last update on that rider's callout and shift pack cohesion status to **yellow**.
2. **Given** a rider has no connectivity for more than 60 seconds, **When** peers view the live map, **Then** pack cohesion transitions to **red** and pins that rider at their **last known location** with an updating elapsed-time label (for example, `"Last seen 2m ago"`).
3. **Given** a rider's own device loses connectivity mid-ride, **When** that rider glances at their screen, **Then** a prominent offline banner informs them that they are disconnected from the group while their position continues to be captured locally.
4. **Given** a previously unreachable rider regains connectivity, **When** their device reconnects, **Then** their live dot resumes updating on peer maps, locally buffered trail points synchronize, and pack cohesion recalculates automatically.

---

### User Story 3 - Low-Friction Ride Setup, Mixed-Device Invite & Privacy-Scoped Join (Priority: P2)

A ride organizer creates a planned ride with a name, scheduled start time, meeting point, destination, optional stops, and Leader/Sweep role assignments, then shares a single invite link or scannable QR code so all 3–8 riders can join quickly regardless of smartphone platform—with zero subscription paywalls and no public social profiles. Live location sharing activates only during an active ride with explicit consent and stops automatically when a rider leaves or the ride ends, protecting home and motorcycle-storage privacy.

**Why this priority**: Whole-group adoption is essential for a group map to work; removing platform exclusion, paywalls, and privacy concerns prevents the common failure mode where only part of the group participates.

**Independent Test**: Can be tested by creating a ride on one device, joining via link and QR code from multiple devices across both major smartphone platforms, confirming the shared roster and planned route before start, and verifying location sharing ceases immediately when a rider leaves or the ride ends.

**Acceptance Scenarios**:

1. **Given** an organizer planning a group ride, **When** they enter a ride name, start time, meeting point, destination, and optional stops, **Then** the ride is created with a planned route corridor and a unique shareable invite link and QR code.
2. **Given** an invitee on any supported smartphone platform receiving the invite link or scanning the QR code, **When** they accept the invite, **Then** they join the ride roster with their display name and role (Leader, Sweep, or Rider) without encountering a paywall or public social profile requirement.
3. **Given** a planned ride that has not started yet, **When** participants open the ride screen, **Then** no live rider locations are shared until the leader starts the ride and each rider grants explicit active-ride location consent.
4. **Given** an active ride, **When** a participant leaves the ride or the leader ends the ride, **Then** live location broadcasting stops immediately for the affected rider(s) and ride locations remain strictly inaccessible outside that ride's participant list.

---

### User Story 4 - Live Ride Progress Sheet, Pause/Resume & One-Tap Peer Check-In (Priority: P2)

Beneath the live map, a clean, collapsible bottom panel gives each rider an instant summary of ride progress: hero distance completed (for example, `"11.6 km completed"`), a linear route progress bar showing completed vs. total route distance and percentage complete, and a concise three-metric strip showing average speed, moving time, and distance remaining. Along the bottom of the panel, riders have two large, glove-friendly single-tap controls: a contextual quick peer check-in button (for example, `"Send Mia a wave"` to nudge a friend ahead/behind without typing) and a circular pause/resume control for stops.

**Why this priority**: Gives riders clear trip progress and frictionless one-tap peer acknowledgment without cluttering the map or requiring unsafe typing while stopped at a light or pull-off.

**Independent Test**: Can be tested during an active ride by verifying real-time updates to distance completed, progress bar percentage, average speed, moving time, and distance remaining; toggling pause/resume and verifying moving-time pause and peer paused status; and sending a one-tap wave to a peer and confirming delivery with cooldown protection.

**Acceptance Scenarios**:

1. **Given** an active ride along a planned route, **When** a rider glances at the bottom ride-progress panel, **Then** they see live distance completed, a linear route progress bar with completed-of-total distance and percentage, average speed, moving time, and distance remaining.
2. **Given** a rider wants to view more of the live map, **When** they collapse or expand the bottom panel via its drag handle, **Then** the panel smoothly adjusts while keeping core ride status visible.
3. **Given** an active ride with peers on the map, **When** a rider taps the one-tap peer check-in action (such as `"Send Mia a wave"`), **Then** the targeted peer receives a brief, non-intrusive wave notification and the sender sees confirmation, with a brief cooldown preventing accidental repeated nudges.
4. **Given** a rider stops briefly for fuel or a break, **When** they tap the Pause button, **Then** moving time pauses, their status indicates paused/stopped to peers, and tapping Resume immediately restarts moving-time tracking and live movement status.

---

### User Story 5 - Low-Distraction Split Alerts, Regroup Prompts & External Navigation Handoff (Priority: P2)

Because manipulating a phone screen while riding a motorcycle is hazardous, riders receive concise, debounced eyes-up alerts (audible or notification cues) when a separation, lost-contact, or rejoin event occurs—even when the phone is locked in a pocket or running behind another app. During a confirmed split, the leader sees a suggested regroup point ahead along the route, and a separated rider can trigger a one-tap "Rejoin Group" handoff that opens their preferred turn-by-turn navigation app already pointed toward the pack or regroup point.

**Why this priority**: Keeps the companion safe and glanceable while coexisting cleanly alongside riders' existing navigation apps instead of duplicating full turn-by-turn navigation.

**Independent Test**: Can be tested by triggering a separation with one phone locked/backgrounded and verifying debounced alert delivery, leader regroup suggestion display, and one-tap handoff to the device's external turn-by-turn navigation app.

**Acceptance Scenarios**:

1. **Given** an active ride with a participant's app running in the foreground or background, **When** a confirmed red separation or lost-contact event occurs, **Then** riders receive a concise, debounced alert identifying who fell behind or lost contact without repeated alert spam.
2. **Given** a confirmed pack split, **When** the ride leader views the live ride screen or alert banner, **Then** the app displays a suggested regroup point ahead along the route (such as an upcoming planned stop or nearby pull-off location).
3. **Given** a separated rider who has safely stopped or taps the rejoin control, **When** they select "Rejoin Group", **Then** the app launches the rider's preferred external turn-by-turn navigation app pre-filled with the regroup point or current pack location.

---

### User Story 6 - Peer Assistance Signal, Non-Emergency Safeguards & Private Post-Ride Summary (Priority: P3)

A rider encountering a mechanical issue, fuel concern, or unscheduled stop can update their status (such as Stopped or Low Fuel) or activate a prominent "Need Help" signal so all group members immediately see who needs assistance and where they are located. The app clearly communicates that it is a peer coordination companion—not an official emergency dispatch service—and provides direct access to native emergency calling. After the leader ends the ride, participants can review a private post-ride summary of the trip.

**Why this priority**: Covers real-world roadside assistance and post-ride closure while enforcing clear safety disclaimers and platform location-service compliance.

**Independent Test**: Can be tested by triggering "Need Help" from one participant's device, confirming high-visibility peer notification, map highlight, and non-emergency disclaimer/emergency-call option, then ending the ride and confirming the private summary displays accurately for participants only.

**Acceptance Scenarios**:

1. **Given** an active ride, **When** a rider triggers "Need Help", **Then** all other participants receive an immediate high-priority alert and map highlight showing the rider's name and current (or last known) location, while the requester's screen reminds them the app does not contact emergency services and provides a direct option to place a native emergency call.
2. **Given** a rider enabling active-ride location sharing for the first time, **When** they review the permission prompt and onboarding notice, **Then** the app clearly explains active-ride background location usage, cellular/battery limitations, and the non-emergency disclaimer.
3. **Given** the leader ends an active ride, **When** participants open the completed ride, **Then** they view a private timeline summary showing total distance, duration, stops visited, attendance, and key events (splits, regroups, and assistance signals) visible only to that ride's participants.

---

### Edge Cases

- **Brief GPS jitter or short tunnel pass**: Position fluctuations or connectivity gaps lasting under 30 seconds MUST NOT trigger false yellow or red alerts.
- **Traffic-light split that resolves quickly**: If a trailing rider stops at a traffic signal and resumes closing the gap within the 45-second separation debounce window, the group does not receive a red separation alert.
- **Missed turn off-route near the pack**: A rider who takes a wrong turn and deviates >150 m laterally off the planned route for ≥30 seconds triggers a red separation state even if their straight-line distance from the pack is still under 500 m.
- **Spontaneous ride without a predefined route**: When a leader starts a ride without specifying a destination or route polyline, pack cohesion falls back gracefully to inter-rider spread distance, and the bottom progress panel shows distance completed, moving time, and average speed while omitting total-route percentage and remaining distance.
- **Overlapping peer callouts in 3–8 rider groups**: When multiple riders are near each other on the map, callout visibility prioritizes separated, unreachable, or assistance-requesting riders first (then the selected or nearest ahead/behind peer) so labels remain readable without clutter; tapping any rider dot reveals their ahead/behind distance callout.
- **Paused rider while pack continues moving**: Pausing stops moving-time accumulation and marks the rider as paused/stopped to peers, while pack cohesion still honestly alerts the group if the moving pack pulls past separation thresholds.
- **Wave / check-in spam prevention**: One-tap peer waves enforce a short cooldown per recipient so riders are never distracted by repeated chimes while riding.
- **Leader loses connectivity or leaves mid-ride**: The ride remains active for remaining participants, the leader is marked unreachable at their last known location like any other rider, and the Sweep (or another designated participant) can still end the ride.
- **Locked screen / pocketed phone during a 2–3 hour ride**: Background location updates and split/assistance alerts continue operating reliably without manual re-activation when the phone screen is off.
- **Solo start / waiting for pack**: While fewer than two active participants are transmitting locations, the map displays a neutral waiting state instead of triggering false split alerts.
- **Home and storage-location privacy**: Ride participation and location sharing are strictly ephemeral to the active ride session and never broadcast to public feeds or non-participants.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST allow a ride organizer to create a ride specifying a title, scheduled start time, meeting point, optional destination and ordered stops, and Leader/Sweep role assignments.
- **FR-002**: System MUST generate a unique shareable invite link and scannable QR code per ride allowing 3–8 riders across mixed smartphone platforms to join without subscription paywalls or public social profiles.
- **FR-003**: System MUST display a minimalist, glanceable live route map during active rides featuring a floating header chip (ride title, live status dot, and active participant count), back and recenter controls, distinct start and finish markers, solid completed vs. dashed remaining route styling, individual participant dots/avatars distinguishing Leader, Sweep, and Rider roles, relative ahead/behind distance callouts for peers, and a highlighted pack-span ribbon along the route spanning the active group.
- **FR-004**: System MUST evaluate pack cohesion along the planned route curve (falling back to inter-rider spread distance when no route is defined) and render the pack ribbon in **green** (healthy: all active riders live and within 250 m along the route), **yellow** (warning: 250–500 m along-route stretch or 30–60 seconds signal staleness), or **red** (separated: any rider >500 m along-route for ≥45 seconds, >150 m laterally off-route for ≥30 seconds, or >60 seconds without contact).
- **FR-005**: System MUST debounce separation and off-route detections so momentary location jitter and brief traffic-light stops do not generate false red alerts.
- **FR-006**: System MUST distinguish live rider positions from stale or unreachable riders by displaying a timestamped **last known location** marker and continuously updating elapsed time since last contact on the rider's callout whenever updates pause, never showing stale positions as live.
- **FR-007**: System MUST display an unmistakable offline status indicator on a disconnected rider's own device, buffer location trail points locally while offline, and automatically resume live updates and synchronize buffered points when connectivity returns.
- **FR-008**: System MUST deliver concise, debounced split, lost-contact, and rejoin alerts that reach riders whether the app is open on screen or running in the background.
- **FR-009**: System MUST present the ride leader with a regroup location suggestion along the route when a confirmed red separation occurs.
- **FR-010**: System MUST provide a one-tap "Rejoin Group" action that hands off the regroup point or pack target location to the rider's external turn-by-turn navigation app.
- **FR-011**: System MUST allow participants to signal basic ride statuses (Riding, Stopped, Low Fuel) and trigger a high-visibility "Need Help" alert displaying their identity and current or last known location to all active ride members.
- **FR-012**: System MUST display prominent non-emergency disclaimers during onboarding and alongside "Need Help" clarifying that the app is not a replacement for official emergency services, and MUST provide a direct option to initiate a native emergency phone call.
- **FR-013**: System MUST obtain explicit rider consent with clear explanations before collecting foreground or active-ride background location data, and MUST stop collecting and broadcasting location immediately when a rider leaves the ride or the leader ends the ride.
- **FR-014**: System MUST scope all ride rosters, live positions, and post-ride summaries strictly to invited participants of that ride, with no public feeds, follower graphs, or default-public ride history.
- **FR-015**: System MUST allow the ride leader (or Sweep as fallback if the leader is unreachable) to start and end a ride, and allow any participant to leave an active ride at any time.
- **FR-016**: System MUST generate a private post-ride summary upon ride completion containing ride distance, duration, stops, participant attendance, and notable timeline events (splits, regroups, and assistance signals).
- **FR-017**: System MUST manage active-ride location update cadence and background activity to preserve battery life and avoid operating-system termination during continuous 2–3 hour rides.
- **FR-018**: System MUST display a collapsible bottom ride-progress panel during active rides showing distance completed, a linear route progress bar with completed-of-total distance and completion percentage (when a planned route exists), average speed, moving time, and distance remaining.
- **FR-019**: System MUST provide a prominent single-tap Pause/Resume control on the live ride screen that pauses moving-time tracking and surfaces a paused/stopped state to peers without silently dropping the rider from the ride.
- **FR-020**: System MUST provide a prominent one-tap peer check-in ("wave") action on the live ride screen targeting a relevant peer (such as a rider ahead or behind) with subtle delivery confirmation and cooldown rate-limiting to avoid rider distraction.
- **FR-021**: System MUST prioritize map peer-callout display in 3–8 rider groups to avoid overlapping labels—surfacing separated, unreachable, or assistance-requesting riders first and allowing riders to inspect any peer's ahead/behind distance on tap.

### Key Entities *(include if feature involves data)*

- **Ride**: A planned, active, or completed group riding session containing title, scheduled time, status (Planned, Active, Ended), meeting point, optional destination and ordered stops, planned route corridor, total planned distance, unique invite token, and start/end timestamps.
- **Participant (Ride Member)**: A rider associated with a specific ride, including display name, optional avatar/initial badge, assigned role (Leader, Sweep, Rider), participation state (Joined, Active, Paused, Left), ride status (Riding, Stopped, Low Fuel, Need Help), and optional motorcycle fuel-range profile.
- **Location Snapshot**: A timestamped geographic reading for an active participant, including position, movement state, along-route progress, relative ahead/behind distance from peers, lateral off-route distance, freshness state (Live, Stale, Unreachable/Last Known), and last-contact timestamp.
- **Ride Progress Metrics**: Per-rider live trip summary during an active ride, including distance completed, distance remaining, route completion percentage, moving time, average speed, and pause state.
- **Pack Cohesion State**: Real-time summary of group health for an active ride, including overall status (Green, Yellow, Red), pack-span boundaries along the route, affected separated or unreachable participants with reason and duration, and active regroup suggestion.
- **Peer Check-In (Wave)**: A lightweight one-tap acknowledgment sent from one active participant to another (sender, recipient, timestamp, and cooldown state).
- **Ride Event**: A timestamped milestone recorded for the private post-ride summary (ride started, split detected, contact lost, regroup suggested, rider rejoined, assistance requested, ride ended).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In multi-device field rides of 3–8 riders spanning both major smartphone platforms, 100% of invited riders complete invite join in under 2 minutes and remain visible on the live pack map for the full ride.
- **SC-002**: When a rider falls beyond the separation threshold, turns off-route, or loses connectivity, the rest of the group sees the red state with the rider's timestamped last known location and receives an alert within 60 seconds of the threshold being crossed.
- **SC-003**: Across intermittent rural cellular drops exceeding 60 seconds, 100% of affected riders transition to an explicit unreachable/last-known state with elapsed time rather than frozen live indicators, and resume live updates within 30 seconds of regaining connectivity.
- **SC-004**: At least 90% of riders in field testing report being able to tell pack cohesion health, peer ahead/behind distance, and ride progress in a single glance (under 2 seconds) or via eyes-up alert cues without manipulating their phone while moving.
- **SC-005**: Participating smartphones sustain a continuous 2–3 hour outdoor group ride without unexpected background tracking suspension or app-induced thermal shutdowns, keeping app battery draw at or below 15% per riding hour.
- **SC-006**: After initial multi-device field testing, the test riding group chooses to use the app again on subsequent group rides rather than reverting solely to general-purpose location sharing or manual mirror-checking.
- **SC-007**: Riders can pause/resume ride tracking or send a one-tap peer check-in ("wave") in a single tap without leaving the live ride map.

## Assumptions

- **Initial audience and distribution**: Built first as a personal/local-group utility for casual 3–8 rider motorcycle groups (validated with the author's own riding group), with any future public app-store release offered free rather than as a commercial subscription product.
- **Explicit v1 exclusions**: Built-in turn-by-turn offline navigation, curvy-route planning, social networking feeds, certified emergency dispatch, phone-only multi-hundred-meter highway mesh networking, external radio/satellite hardware integration, vehicle dashboard projection displays, and cycling-specific workflows or bike-computer integrations are out of scope for this phase.
- **Default cohesion thresholds**: Initial thresholds (Green: ≤250 m along-route and live; Yellow: 250–500 m along-route or 30–60 s stale; Red: >500 m along-route for ≥45 s, >150 m off-route for ≥30 s, or >60 s offline) represent reasonable motorcycle road-speed defaults that will be tuned based on initial multi-device field rides.
- **Distance and speed units**: Live ride progress metrics display in metric (km, km/h) by default per the target visual mockup, with future unit preference (imperial mi / mph) easy to support without changing core behavior.
- **Device and navigation baseline**: Riders carry smartphones with location services and cellular data (with intermittent rural dead zones expected) and already have a preferred turn-by-turn navigation app installed for external rejoin handoff.
- **Cross-platform continuity**: The specification builds on the existing cross-platform codebase direction so mixed-device riding groups can participate together without a single-platform rewrite.
