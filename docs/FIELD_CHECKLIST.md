# Multi-device field checklist

Use 3–8 phones (mixed iOS and Android) on the same ride.

## Prep

- [ ] API healthy at `http://<mac-lan-ip>:5080/health`
- [ ] Each device builds with `--dart-define=API_BASE=http://<mac-lan-ip>:5080`
- [ ] Location permission granted (When In Use / Always for live ride)
- [ ] Onboarding active-ride location & non-emergency notice accepted

## Ride setup & mixed-device join

- [ ] Leader creates a planned ride (or spontaneous open ride without destination)
- [ ] Invite QR / link opens across iOS & Android with zero paywall in under 2 minutes
- [ ] Non-member receives `403 Forbidden` on ride & timeline endpoints

## Live Pack-Ribbon & progress sheet

- [ ] Minimalist light map renders ride title chip, friend count, completed vs. dashed remaining route
- [ ] Pack-span ribbon stays **Green** (≤250 m), turns **Yellow** (250–500 m stretch), and turns **Red** (>500 m for ≥45 s or >150 m off-route for ≥30 s)
- [ ] Prioritized peer callout displays ahead/behind distance without overlapping labels
- [ ] Bottom progress sheet updates km completed, `%` progress bar, average speed, moving time, and km remaining
- [ ] Pause/Resume pauses moving time and marks rider `Paused` for peers
- [ ] One-tap **Send wave** delivers peer wave and enforces 30 s cooldown

## Cellular dead-zone honesty & background alerts

- [ ] Enable Airplane Mode on one phone → disconnected device shows offline banner & local buffer count
- [ ] Peer maps mark disconnected rider **Stale** (Yellow) at 30 s and **Offline** (Red) at 60 s with `"Last seen Xm ago"`
- [ ] Disable Airplane Mode → buffered pings flush and rider returns to **Live** within 30 s
- [ ] Locked/backgrounded phone receives debounced split alert and one-tap **Rejoin Group** opens Apple Maps (iOS) or Google Maps (Android)

## Safety, battery & private summary

- [ ] **Need Help** displays non-emergency disclaimer ("not a replacement for 911") + native emergency dialer button
- [ ] Continuous 2–3 hour ride completes without OS background kills or thermal shutdowns (≤15%/hr battery draw)
- [ ] Leader (or Sweep if Leader offline/left) ends ride → GPS stops immediately on all devices and private timeline shows events
