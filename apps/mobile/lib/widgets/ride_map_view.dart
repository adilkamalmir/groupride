import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:latlong2/latlong.dart';

import '../models/models.dart';
import '../theme.dart';
import 'app_map_style.dart';
import 'peer_callout_chip.dart';
import 'rider_letter_marker.dart';

class RideMapView extends StatelessWidget {
  const RideMapView({
    super.key,
    required this.ride,
    this.riders = const [],
    this.cohesion,
    this.selfUserId,
    this.selectedPeerUserId,
    this.extraElapsedSeconds = 0,
    this.height = 240,
    this.fullScreen = false,
    this.showLegend = true,
    this.interactive = true,
    this.mapController,
    this.onMarkerTap,
    this.onPeerTap,
    this.onBack,
    this.onRecenter,
  });

  final Ride ride;
  final List<RiderLocation> riders;
  final PackCohesionSnapshot? cohesion;
  final String? selfUserId;
  final String? selectedPeerUserId;
  final int extraElapsedSeconds;
  final double height;
  final bool fullScreen;
  final bool showLegend;
  final bool interactive;
  final MapController? mapController;
  final void Function(RiderLocation rider)? onMarkerTap;
  final void Function(RiderCohesionStatus peer)? onPeerTap;
  final VoidCallback? onBack;
  final VoidCallback? onRecenter;

  @override
  Widget build(BuildContext context) {
    final route = _parseRoute(ride.routePolyline);
    final cohesionRiders = cohesion?.riders ?? const <RiderCohesionStatus>[];
    final selfCohesion =
        cohesionRiders.where((r) => r.userId == selfUserId).firstOrNull;
    final priorityPeer = selectPriorityPeer(
      riders: cohesionRiders,
      selfUserId: selfUserId,
      selectedUserId: selectedPeerUserId,
    );

    final center = cohesionRiders.isNotEmpty
        ? LatLng(cohesionRiders.first.lat, cohesionRiders.first.lng)
        : riders.isNotEmpty
            ? LatLng(riders.first.lat, riders.first.lng)
            : LatLng(ride.meetLat, ride.meetLng);

    final polylines = <Polyline>[];
    if (route.length >= 2) {
      final splitIdx = _closestRouteIndex(route, selfCohesion);
      if (splitIdx != null && splitIdx > 0 && splitIdx < route.length - 1) {
        polylines.addAll(
          AppMapStyle.routePolylines(
            route.sublist(0, splitIdx + 1),
            width: 5,
            color: AppMapStyle.routeBlue,
          ),
        );
        polylines.addAll(
          AppMapStyle.routePolylines(
            route.sublist(splitIdx),
            width: 4,
            dashed: true,
            color: AppMapStyle.routeRemaining,
          ),
        );
      } else {
        polylines.addAll(
          AppMapStyle.routePolylines(
            route,
            width: 4.5,
            dashed: fullScreen,
            color: fullScreen ? AppMapStyle.routeRemaining : AppMapStyle.routeBlue,
          ),
        );
      }
    }

    if (cohesion != null && cohesion!.packSpanPolyline.length >= 2) {
      polylines.addAll(
        AppMapStyle.packRibbonPolylines(
          cohesion!.packSpanPolyline.map((p) => LatLng(p.lat, p.lng)).toList(),
          cohesion!.level,
        ),
      );
    }

    final markers = <Marker>[
      AppMapStyle.startRingMarker(LatLng(ride.meetLat, ride.meetLng)),
      if (ride.destinationLat != null && ride.destinationLng != null)
        AppMapStyle.finishFlagMarker(
          LatLng(ride.destinationLat!, ride.destinationLng!),
        ),
      ...ride.stops.map(
        (s) => AppMapStyle.pin(
          point: LatLng(s.lat, s.lng),
          color: AppTheme.fuel,
          icon: s.kind == 'fuel' ? Icons.local_gas_station : Icons.place,
          size: 30,
        ),
      ),
    ];

    if (cohesionRiders.isNotEmpty) {
      for (final r in cohesionRiders) {
        final isSelf = r.userId == selfUserId;
        markers.add(
          Marker(
            point: LatLng(r.lat, r.lng),
            width: isSelf ? 30 : 62,
            height: isSelf ? 30 : 54,
            child: GestureDetector(
              onTap: () {
                if (!isSelf) onPeerTap?.call(r);
              },
              child: RiderLetterMarker(
                displayName: r.displayName,
                status: r.status,
                role: r.role,
                isOffline: r.isOffline,
                isSelf: isSelf,
                showName: !isSelf,
              ),
            ),
          ),
        );
      }
    } else {
      for (final r in riders) {
        final isSelf = r.userId == selfUserId;
        markers.add(
          Marker(
            point: LatLng(r.lat, r.lng),
            width: isSelf ? 30 : 62,
            height: isSelf ? 30 : 54,
            child: GestureDetector(
              onTap: onMarkerTap == null ? null : () => onMarkerTap!(r),
              child: RiderLetterMarker(
                displayName: r.displayName,
                status: r.status,
                role: r.role,
                isSelf: isSelf,
                showName: !isSelf,
              ),
            ),
          ),
        );
      }
    }

    final mapWidget = Stack(
      children: [
        FlutterMap(
          mapController: mapController,
          options: MapOptions(
            initialCenter: center,
            initialZoom: 12.5,
            interactionOptions: InteractionOptions(
              flags: interactive ? InteractiveFlag.all : InteractiveFlag.none,
            ),
          ),
          children: [
            AppMapStyle.tileLayer(),
            if (polylines.isNotEmpty) PolylineLayer(polylines: polylines),
            MarkerLayer(markers: markers),
          ],
        ),
        if (fullScreen) ...[
          Positioned(
            top: MediaQuery.of(context).padding.top + 10,
            left: 16,
            right: 16,
            child: Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                if (onBack != null)
                  _CircleMapButton(
                    icon: Icons.chevron_left,
                    onTap: onBack!,
                    tooltip: 'Back',
                  )
                else
                  const SizedBox(width: 42),
                if (onRecenter != null)
                  _CircleMapButton(
                    icon: Icons.near_me_rounded,
                    onTap: onRecenter!,
                    tooltip: 'Recenter',
                  ),
              ],
            ),
          ),
          Positioned(
            top: MediaQuery.of(context).padding.top + 64,
            left: 16,
            child: _RideTitleChip(
              rideName: ride.name,
              level: cohesion?.level ?? 'Waiting',
              friendCount: cohesionRiders.isNotEmpty
                  ? (cohesionRiders.length - 1).clamp(0, 99)
                  : (riders.length - 1).clamp(0, 99),
            ),
          ),
          if (priorityPeer != null)
            Positioned(
              top: MediaQuery.of(context).padding.top + 132,
              right: 16,
              left: 80,
              child: Align(
                alignment: Alignment.centerRight,
                child: PeerCalloutChip(
                  peer: priorityPeer,
                  self: selfCohesion,
                  extraElapsedSeconds: extraElapsedSeconds,
                  onTap: () => onPeerTap?.call(priorityPeer),
                ),
              ),
            ),
        ],
      ],
    );

    if (fullScreen) return mapWidget;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        ClipRRect(
          borderRadius: BorderRadius.circular(16),
          child: SizedBox(height: height, child: mapWidget),
        ),
        if (showLegend) ...[
          const SizedBox(height: 8),
          Wrap(
            spacing: 12,
            runSpacing: 4,
            children: const [
              _LegendDot(color: AppMapStyle.packGreen, label: 'Intact'),
              _LegendDot(color: AppMapStyle.packYellow, label: 'Stretched'),
              _LegendDot(color: AppMapStyle.packRed, label: 'Split / Offline'),
            ],
          ),
        ],
      ],
    );
  }

  int? _closestRouteIndex(List<LatLng> route, RiderCohesionStatus? self) {
    if (self == null || route.length < 2) return null;
    const dist = Distance();
    final p = LatLng(self.lat, self.lng);
    var bestIdx = 0;
    var bestD = double.infinity;
    for (var i = 0; i < route.length; i++) {
      final d = dist(p, route[i]);
      if (d < bestD) {
        bestD = d;
        bestIdx = i;
      }
    }
    return bestIdx;
  }

  List<LatLng> _parseRoute(String? polyline) {
    if (polyline == null || polyline.isEmpty) {
      return [
        LatLng(ride.meetLat, ride.meetLng),
        ...ride.stops.map((s) => LatLng(s.lat, s.lng)),
        if (ride.destinationLat != null && ride.destinationLng != null)
          LatLng(ride.destinationLat!, ride.destinationLng!),
      ];
    }
    try {
      final decoded = jsonDecode(polyline);
      if (decoded is List) {
        return decoded
            .map((e) {
              final m = Map<String, dynamic>.from(e as Map);
              return LatLng((m['lat'] as num).toDouble(), (m['lng'] as num).toDouble());
            })
            .toList();
      }
    } catch (_) {}
    return [
      LatLng(ride.meetLat, ride.meetLng),
      if (ride.destinationLat != null && ride.destinationLng != null)
        LatLng(ride.destinationLat!, ride.destinationLng!),
    ];
  }
}

class _CircleMapButton extends StatelessWidget {
  const _CircleMapButton({
    required this.icon,
    required this.onTap,
    required this.tooltip,
  });

  final IconData icon;
  final VoidCallback onTap;
  final String tooltip;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: Colors.white,
      shape: const CircleBorder(),
      elevation: 3,
      child: InkWell(
        customBorder: const CircleBorder(),
        onTap: onTap,
        child: Tooltip(
          message: tooltip,
          child: SizedBox(
            width: 42,
            height: 42,
            child: Icon(icon, color: const Color(0xFF0F172A), size: 22),
          ),
        ),
      ),
    );
  }
}

class _RideTitleChip extends StatelessWidget {
  const _RideTitleChip({
    required this.rideName,
    required this.level,
    required this.friendCount,
  });

  final String rideName;
  final String level;
  final int friendCount;

  @override
  Widget build(BuildContext context) {
    final dotColor = AppMapStyle.cohesionColor(level);
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
      decoration: BoxDecoration(
        color: Colors.white.withValues(alpha: 0.94),
        borderRadius: BorderRadius.circular(16),
        boxShadow: const [
          BoxShadow(
            color: Color(0x1F000000),
            blurRadius: 12,
            offset: Offset(0, 3),
          ),
        ],
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        mainAxisSize: MainAxisSize.min,
        children: [
          Text(
            rideName,
            style: const TextStyle(
              color: Color(0xFF0F172A),
              fontSize: 17,
              fontWeight: FontWeight.w700,
              letterSpacing: -0.3,
            ),
          ),
          const SizedBox(height: 3),
          Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              Container(
                width: 8,
                height: 8,
                decoration: BoxDecoration(color: dotColor, shape: BoxShape.circle),
              ),
              const SizedBox(width: 6),
              Text(
                'Live ride · $friendCount ${friendCount == 1 ? 'friend' : 'friends'}',
                style: const TextStyle(
                  color: Color(0xFF475569),
                  fontSize: 12.5,
                  fontWeight: FontWeight.w500,
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}

class _LegendDot extends StatelessWidget {
  const _LegendDot({required this.color, required this.label});
  final Color color;
  final String label;

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Icon(Icons.circle, size: 10, color: color),
        const SizedBox(width: 4),
        Text(label, style: const TextStyle(color: AppTheme.steel, fontSize: 12)),
      ],
    );
  }
}
