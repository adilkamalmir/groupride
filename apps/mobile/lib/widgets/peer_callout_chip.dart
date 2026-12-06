import 'package:flutter/material.dart';
import 'package:latlong2/latlong.dart';

import '../models/models.dart';

/// Selects a single prioritized peer for callout display so 3-8 rider maps never clutter.
/// Priority: Need Help -> Offline/Separated -> Manually selected -> Nearest ahead/behind.
RiderCohesionStatus? selectPriorityPeer({
  required List<RiderCohesionStatus> riders,
  required String? selfUserId,
  String? selectedUserId,
}) {
  final peers = riders.where((r) => r.userId != selfUserId).toList();
  if (peers.isEmpty) return null;

  final help = peers.where((r) => r.isEmergency).toList();
  if (help.isNotEmpty) return help.first;

  final trouble = peers.where((r) => r.isOffline || r.isSeparated).toList();
  if (trouble.isNotEmpty) return trouble.first;

  if (selectedUserId != null) {
    final chosen = peers.where((r) => r.userId == selectedUserId).toList();
    if (chosen.isNotEmpty) return chosen.first;
  }

  final self = riders.where((r) => r.userId == selfUserId).firstOrNull;
  if (self != null && self.alongRouteMeters != null) {
    peers.sort((a, b) {
      final da = ((a.alongRouteMeters ?? 0) - self.alongRouteMeters!).abs();
      final db = ((b.alongRouteMeters ?? 0) - self.alongRouteMeters!).abs();
      return da.compareTo(db);
    });
  } else if (self != null) {
    const dist = Distance();
    final selfPt = LatLng(self.lat, self.lng);
    peers.sort((a, b) => dist(selfPt, LatLng(a.lat, a.lng))
        .compareTo(dist(selfPt, LatLng(b.lat, b.lng))));
  }
  return peers.first;
}

String formatPeerCalloutText({
  required RiderCohesionStatus peer,
  RiderCohesionStatus? self,
  int extraElapsedSeconds = 0,
}) {
  if (peer.isEmergency) {
    return '${peer.displayName} · Needs help';
  }
  if (peer.isOffline || peer.isStale) {
    final secs = peer.secondsSinceLastContact + extraElapsedSeconds;
    final label = secs >= 60 ? '${(secs / 60).floor()}m ago' : '${secs}s ago';
    return '${peer.displayName} · Last seen $label';
  }
  if (peer.isPaused) {
    return '${peer.displayName} · Paused';
  }

  double? deltaMeters;
  bool ahead = true;
  if (self != null &&
      peer.alongRouteMeters != null &&
      self.alongRouteMeters != null) {
    final diff = peer.alongRouteMeters! - self.alongRouteMeters!;
    ahead = diff >= 0;
    deltaMeters = diff.abs();
  } else if (self != null) {
    deltaMeters = const Distance().as(
      LengthUnit.Meter,
      LatLng(self.lat, self.lng),
      LatLng(peer.lat, peer.lng),
    );
    ahead = true;
  }

  if (deltaMeters == null) return peer.displayName;
  final distText = deltaMeters >= 1000
      ? '${(deltaMeters / 1000).toStringAsFixed(1)} km'
      : '${deltaMeters.round()} m';
  final dir = (self != null &&
          peer.alongRouteMeters != null &&
          self.alongRouteMeters != null)
      ? (ahead ? 'ahead' : 'behind')
      : 'away';
  return '${peer.displayName} · $distText $dir';
}

class PeerCalloutChip extends StatelessWidget {
  const PeerCalloutChip({
    super.key,
    required this.peer,
    this.self,
    this.extraElapsedSeconds = 0,
    this.onTap,
  });

  final RiderCohesionStatus peer;
  final RiderCohesionStatus? self;
  final int extraElapsedSeconds;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final text = formatPeerCalloutText(
      peer: peer,
      self: self,
      extraElapsedSeconds: extraElapsedSeconds,
    );
    final isAlert = peer.isEmergency || peer.isOffline || peer.isSeparated;
    final initial = peer.displayName.trim().isNotEmpty
        ? peer.displayName.trim()[0].toUpperCase()
        : '?';

    return Material(
      color: Colors.transparent,
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(24),
        child: Container(
          padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
          decoration: BoxDecoration(
            color: Colors.white,
            borderRadius: BorderRadius.circular(24),
            border: Border.all(
              color: isAlert
                  ? const Color(0xFFEF4444)
                  : const Color(0xFFE2E8F0),
              width: isAlert ? 1.5 : 1,
            ),
            boxShadow: const [
              BoxShadow(
                color: Color(0x22000000),
                blurRadius: 10,
                offset: Offset(0, 3),
              ),
            ],
          ),
          child: Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              CircleAvatar(
                radius: 12,
                backgroundColor: isAlert
                    ? const Color(0xFFEF4444)
                    : const Color(0xFF2563EB),
                child: Text(
                  initial,
                  style: const TextStyle(
                    color: Colors.white,
                    fontSize: 12,
                    fontWeight: FontWeight.w700,
                  ),
                ),
              ),
              const SizedBox(width: 8),
              Flexible(
                child: Text(
                  text,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: TextStyle(
                    color: isAlert
                        ? const Color(0xFFB91C1C)
                        : const Color(0xFF0F172A),
                    fontSize: 13,
                    fontWeight: FontWeight.w600,
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
