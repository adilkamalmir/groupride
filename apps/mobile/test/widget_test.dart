import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:mobile/models/models.dart';
import 'package:mobile/theme.dart';
import 'package:mobile/widgets/need_help_sheet.dart';
import 'package:mobile/widgets/peer_callout_chip.dart';
import 'package:mobile/widgets/ride_progress_sheet.dart';

RiderCohesionStatus _rider({
  required String id,
  required String name,
  String status = 'Riding',
  String freshness = 'Live',
  bool isSeparated = false,
  double? alongRouteMeters,
  int secondsSinceLastContact = 2,
}) {
  return RiderCohesionStatus(
    userId: id,
    displayName: name,
    role: 'Rider',
    status: status,
    lat: 45.4,
    lng: -75.7,
    alongRouteMeters: alongRouteMeters,
    lateralOffRouteMeters: 0,
    freshness: freshness,
    secondsSinceLastContact: secondsSinceLastContact,
    isOffRoute: false,
    isSeparated: isSeparated,
    separationReason: isSeparated ? 'behind' : null,
    distanceCompletedKm: 11.6,
    movingTimeSeconds: 1740,
  );
}

void main() {
  test('status colors map correctly', () {
    expect(AppTheme.statusColor('Riding'), AppTheme.riding);
    expect(AppTheme.statusColor('Emergency'), AppTheme.emergency);
    expect(AppTheme.statusColor('FuelNeeded'), AppTheme.fuel);
    expect(AppTheme.statusColor('Paused'), AppTheme.stopped);
  });

  test('selectPriorityPeer prioritizes Emergency > Offline/Separated > Nearest', () {
    final self = _rider(id: 'self', name: 'Alex', alongRouteMeters: 10000);
    final near = _rider(id: 'near', name: 'Mia', alongRouteMeters: 10200);
    final off = _rider(
      id: 'off',
      name: 'Sam',
      freshness: 'Offline',
      isSeparated: true,
      alongRouteMeters: 9000,
      secondsSinceLastContact: 120,
    );
    final help = _rider(
      id: 'help',
      name: 'Jordan',
      status: 'Emergency',
      alongRouteMeters: 9500,
    );

    expect(
      selectPriorityPeer(riders: [self, near, off], selfUserId: 'self')?.userId,
      'off',
    );
    expect(
      selectPriorityPeer(riders: [self, near, off, help], selfUserId: 'self')
          ?.userId,
      'help',
    );
  });

  testWidgets('PeerCalloutChip formats ahead distance and Last seen label',
      (tester) async {
    final self = _rider(id: 'self', name: 'Alex', alongRouteMeters: 11600);
    final mia = _rider(id: 'mia', name: 'Mia', alongRouteMeters: 14800);
    final sam = _rider(
      id: 'sam',
      name: 'Sam',
      freshness: 'Offline',
      isSeparated: true,
      secondsSinceLastContact: 125,
    );

    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: Column(
            children: [
              PeerCalloutChip(peer: mia, self: self),
              PeerCalloutChip(peer: sam, self: self),
            ],
          ),
        ),
      ),
    );

    expect(find.text('Mia · 3.2 km ahead'), findsOneWidget);
    expect(find.text('Sam · Last seen 2m ago'), findsOneWidget);
  });

  testWidgets('RideProgressSheet shows planned metrics, wave CTA, and pause toggle',
      (tester) async {
    var pausedToggled = false;
    var waved = false;

    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: Stack(
            children: [
              RideProgressSheet(
                metrics: const RideProgressMetrics(
                  distanceCompletedKm: 11.6,
                  totalRouteKm: 28.4,
                  movingTimeSeconds: 1740,
                  isPaused: false,
                ),
                targetPeerName: 'Mia',
                onSendWave: () => waved = true,
                onTogglePause: () => pausedToggled = true,
              ),
            ],
          ),
        ),
      ),
    );

    expect(find.text('11.6'), findsOneWidget);
    expect(find.text('km completed'), findsOneWidget);
    expect(find.text('11.6 of 28.4 km'), findsOneWidget);
    expect(find.text('41%'), findsOneWidget);
    expect(find.text('29:00'), findsOneWidget);
    expect(find.text('16.8'), findsOneWidget);
    expect(find.text('Send Mia a wave'), findsOneWidget);

    await tester.ensureVisible(find.text('Send Mia a wave'));
    await tester.tap(find.text('Send Mia a wave'));
    await tester.ensureVisible(find.byIcon(Icons.pause_rounded));
    await tester.tap(find.byIcon(Icons.pause_rounded));
    expect(waved, isTrue);
    expect(pausedToggled, isTrue);
  });

  testWidgets('NeedHelpSheet displays non-emergency disclaimer and 911 dialer',
      (tester) async {
    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: NeedHelpSheet(
            currentStatus: 'Riding',
            onSetStatus: (_) {},
            onTriggerNeedHelp: (_) {},
          ),
        ),
      ),
    );

    expect(
      find.textContaining('NOT a replacement for 911 or official emergency services'),
      findsOneWidget,
    );
    expect(find.text('Call Emergency Services (911)'), findsOneWidget);
  });
}
