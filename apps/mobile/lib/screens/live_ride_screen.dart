import 'dart:async';
import 'dart:io';

import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:latlong2/latlong.dart';
import 'package:provider/provider.dart';
import 'package:url_launcher/url_launcher.dart';

import '../models/models.dart';
import '../services/auth_service.dart';
import '../services/location_service.dart';
import '../services/notification_service.dart';
import '../services/ride_realtime_service.dart';
import '../services/ride_service.dart';
import '../widgets/need_help_sheet.dart';
import '../widgets/peer_callout_chip.dart';
import '../widgets/ride_map_view.dart';
import '../widgets/ride_progress_sheet.dart';
import 'timeline_screen.dart';

class LiveRideScreen extends StatefulWidget {
  const LiveRideScreen({super.key, required this.rideId, this.autoStartDemo = false});
  final String rideId;
  final bool autoStartDemo;

  @override
  State<LiveRideScreen> createState() => _LiveRideScreenState();
}

class _LiveRideScreenState extends State<LiveRideScreen> {
  Ride? _ride;
  final _mapController = MapController();
  bool _starting = true;
  bool _fitted = false;
  bool _isPaused = false;
  String? _selectedPeerUserId;
  String? _waveToast;
  int _waveCooldownSeconds = 0;
  int _elapsedSinceCohesionTick = 0;
  double _localMovingSeconds = 0;
  Timer? _uiTicker;

  late final RideRealtimeService _realtime;
  late final LocationService _location;

  @override
  void initState() {
    super.initState();
    _realtime = context.read<RideRealtimeService>();
    _location = context.read<LocationService>();
    _bootstrap();
    _uiTicker = Timer.periodic(const Duration(seconds: 1), (_) {
      if (!mounted) return;
      setState(() {
        _elapsedSinceCohesionTick++;
        if (_waveCooldownSeconds > 0) _waveCooldownSeconds--;
        if (!_isPaused && _realtime.cohesion != null) {
          _localMovingSeconds += 1;
        }
      });
    });
  }

  @override
  void dispose() {
    _uiTicker?.cancel();
    _realtime.removeListener(_onRealtime);
    _location.stop();
    _realtime.disconnect();
    super.dispose();
  }

  Future<void> _bootstrap() async {
    await NotificationService.instance.init();
    final auth = context.read<AuthService>();
    final rides = context.read<RideService>();

    final ride = await rides.getRide(widget.rideId);
    if (!mounted) return;
    setState(() => _ride = ride);

    await _realtime.connect(auth.session!.token, ride.id);

    _location.onPing = (ping) async {
      await _realtime.updateLocation(
        lat: ping['lat'] as double,
        lng: ping['lng'] as double,
        speedMps: (ping['speedMps'] as num?)?.toDouble(),
        heading: (ping['heading'] as num?)?.toDouble(),
        accuracy: (ping['accuracy'] as num?)?.toDouble(),
      );
    };

    try {
      await _location.start(intervalSeconds: ride.pingIntervalSeconds);
    } catch (_) {
      // Allow map viewing even if simulator/device GPS is delayed.
    }

    if (!mounted) return;
    setState(() => _starting = false);
    _realtime.addListener(_onRealtime);

    if (widget.autoStartDemo) {
      WidgetsBinding.instance.addPostFrameCallback((_) async {
        if (!mounted) return;
        try {
          await context.read<RideService>().startDemo(ride.id);
        } catch (_) {}
      });
    }
  }

  void _onRealtime() {
    if (!mounted) return;
    if (_realtime.rideCompleted) {
      _goToTimeline();
      return;
    }

    if (_realtime.cohesion != null) {
      _elapsedSinceCohesionTick = 0;
      final me = context.read<AuthService>().userId;
      final self = _realtime.cohesion!.riders
          .where((r) => r.userId == me)
          .firstOrNull;
      if (self != null) {
        _isPaused = self.isPaused;
        if (self.movingTimeSeconds > _localMovingSeconds) {
          _localMovingSeconds = self.movingTimeSeconds;
        }
      }
    }

    if (_realtime.lastWave != null) {
      final w = _realtime.lastWave!;
      _waveToast = '${w.fromDisplayName} sent ${w.toDisplayName} a wave!';
    }

    setState(() {});
    if (!_fitted) _fitToPack();
  }

  Future<void> _goToTimeline() async {
    if (!mounted) return;
    _realtime.removeListener(_onRealtime);
    await _location.stop();
    await _realtime.disconnect();
    if (!mounted) return;
    await Navigator.of(context).pushReplacement(
      MaterialPageRoute(builder: (_) => TimelineScreen(rideId: widget.rideId)),
    );
  }

  void _fitToPack() {
    final pts = <LatLng>[];
    final cohesionRiders = _realtime.cohesion?.riders ?? const [];
    if (cohesionRiders.isNotEmpty) {
      pts.addAll(cohesionRiders.map((r) => LatLng(r.lat, r.lng)));
    } else if (_realtime.riders.isNotEmpty) {
      pts.addAll(_realtime.riders.map((r) => LatLng(r.lat, r.lng)));
    }
    if (pts.isEmpty) return;

    if (pts.length == 1) {
      _mapController.move(pts.first, 14);
    } else {
      final bounds = LatLngBounds.fromPoints(pts);
      _mapController.fitCamera(
        CameraFit.bounds(bounds: bounds, padding: const EdgeInsets.all(72)),
      );
    }
    _fitted = true;
  }

  Future<void> _rejoinGroup() async {
    final target = await _realtime.requestRejoin('group');
    if (target == null) return;
    final uri = Platform.isIOS
        ? Uri.parse('https://maps.apple.com/?daddr=${target.lat},${target.lng}&dirflg=d')
        : Uri.parse('https://www.google.com/maps/dir/?api=1&destination=${target.lat},${target.lng}&travelmode=driving');
    if (await canLaunchUrl(uri)) {
      await launchUrl(uri, mode: LaunchMode.externalApplication);
    }
  }

  Future<void> _sendWave(String targetUserId) async {
    final ack = await _realtime.sendWave(targetUserId);
    if (!mounted || ack == null) return;
    final accepted = ack['accepted'] as bool? ?? false;
    final remaining = ack['cooldownRemainingSeconds'] as int? ?? 30;
    setState(() {
      _waveCooldownSeconds = accepted ? 30 : remaining;
    });
  }

  Future<void> _togglePause() async {
    final next = !_isPaused;
    setState(() => _isPaused = next);
    await _realtime.setPaused(next);
  }

  Future<void> _leaveRide() async {
    await _location.stop();
    await _realtime.disconnect();
    if (!mounted) return;
    await context.read<RideService>().leaveRide(widget.rideId);
    if (mounted) Navigator.of(context).pop();
  }

  Future<void> _endRide() async {
    await context.read<RideService>().endRide(widget.rideId);
    await _goToTimeline();
  }

  void _openNeedHelpSheet(String currentStatus) {
    showModalBottomSheet(
      context: context,
      builder: (_) => NeedHelpSheet(
        currentStatus: currentStatus,
        onSetStatus: (s) => _realtime.setStatus(s),
        onTriggerNeedHelp: (type) async {
          final pos = _location.lastPosition;
          await _realtime.raiseEmergency(
            type: type,
            lat: pos?.latitude ?? _ride?.meetLat ?? 0,
            lng: pos?.longitude ?? _ride?.meetLng ?? 0,
          );
        },
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final ride = _ride;
    final me = context.watch<AuthService>().userId;
    final offline = context.watch<LocationService>().isOffline;
    final bufCount = context.watch<LocationService>().bufferedCount;
    final rt = context.watch<RideRealtimeService>();

    if (_starting || ride == null) {
      return const Scaffold(body: Center(child: CircularProgressIndicator()));
    }

    final cohesionRiders = rt.cohesion?.riders ?? const <RiderCohesionStatus>[];
    final selfCohesion =
        cohesionRiders.where((r) => r.userId == me).firstOrNull;
    final priorityPeer = selectPriorityPeer(
      riders: cohesionRiders,
      selfUserId: me,
      selectedUserId: _selectedPeerUserId,
    );

    final isLeader = ride.members.any(
      (m) => m.userId == me && m.role.toLowerCase() == 'leader',
    );
    final isSweep = ride.members.any(
      (m) => m.userId == me && m.role.toLowerCase() == 'sweep',
    );
    final leaderCohesion = cohesionRiders
        .where((r) => r.role.toLowerCase() == 'leader')
        .firstOrNull;
    final canEndRide = isLeader ||
        (isSweep && (leaderCohesion == null || leaderCohesion.isOffline));

    final metrics = RideProgressMetrics(
      distanceCompletedKm: selfCohesion?.distanceCompletedKm ?? 0,
      totalRouteKm: ride.totalRouteDistanceKm,
      movingTimeSeconds: _localMovingSeconds,
      isPaused: _isPaused,
    );

    return Scaffold(
      body: Stack(
        children: [
          Positioned.fill(
            child: RideMapView(
              ride: ride,
              riders: rt.riders,
              cohesion: rt.cohesion,
              selfUserId: me,
              selectedPeerUserId: _selectedPeerUserId,
              extraElapsedSeconds: _elapsedSinceCohesionTick,
              fullScreen: true,
              showLegend: false,
              mapController: _mapController,
              onBack: () => Navigator.of(context).pop(),
              onRecenter: _fitToPack,
              onPeerTap: (peer) =>
                  setState(() => _selectedPeerUserId = peer.userId),
            ),
          ),
          // Top-right quick actions (Need Help + Ride menu) below recenter button
          Positioned(
            top: MediaQuery.of(context).padding.top + 62,
            right: 16,
            child: Column(
              children: [
                FloatingActionButton.small(
                  heroTag: 'help_fab',
                  backgroundColor: Colors.white,
                  foregroundColor: const Color(0xFFEF4444),
                  onPressed: () =>
                      _openNeedHelpSheet(selfCohesion?.status ?? 'Riding'),
                  tooltip: 'Status / Need Help',
                  child: const Icon(Icons.warning_amber_rounded),
                ),
                const SizedBox(height: 8),
                Material(
                  color: Colors.white,
                  shape: const CircleBorder(),
                  elevation: 3,
                  child: PopupMenuButton<String>(
                    icon: const Icon(Icons.more_horiz, color: Color(0xFF0F172A)),
                    onSelected: (value) async {
                      if (value == 'leave') await _leaveRide();
                      if (value == 'end') await _endRide();
                    },
                    itemBuilder: (_) => [
                      const PopupMenuItem(
                        value: 'leave',
                        child: Text('Leave ride'),
                      ),
                      if (canEndRide)
                        const PopupMenuItem(
                          value: 'end',
                          child: Text('End ride'),
                        ),
                    ],
                  ),
                ),
              ],
            ),
          ),
          // Top status banners (Offline, Emergency, Regroup, Wave)
          Positioned(
            top: MediaQuery.of(context).padding.top + 184,
            left: 16,
            right: 16,
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                if (offline)
                  _AlertBanner(
                    color: const Color(0xFF1E293B),
                    icon: Icons.cloud_off,
                    text:
                        'Offline — buffering location ($bufCount queued)',
                  ),
                if (rt.lastEmergency != null)
                  Builder(
                    builder: (context) {
                      final em = rt.lastEmergency!;
                      final emergencyId = em['emergencyId']?.toString() ?? '';
                      final ackBy = em['acknowledgedByName']?.toString();
                      final msg = ackBy == null
                          ? '${em['displayName']} needs help (${em['type']})'
                          : '${em['displayName']} needs help (${em['type']}) · Ack by $ackBy';
                      return _AlertBanner(
                        color: const Color(0xFFDC2626),
                        icon: Icons.warning_amber_rounded,
                        text: msg,
                        trailing: emergencyId.isEmpty
                            ? null
                            : Row(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  if (ackBy == null)
                                    TextButton(
                                      style: TextButton.styleFrom(
                                        foregroundColor: Colors.white,
                                        padding: const EdgeInsets.symmetric(
                                          horizontal: 8,
                                          vertical: 4,
                                        ),
                                        minimumSize: Size.zero,
                                        tapTargetSize:
                                            MaterialTapTargetSize.shrinkWrap,
                                      ),
                                      onPressed: () async {
                                        try {
                                          await rt.acknowledgeEmergency(
                                            emergencyId,
                                          );
                                        } catch (e) {
                                          if (!context.mounted) return;
                                          ScaffoldMessenger.of(context)
                                              .showSnackBar(
                                            SnackBar(
                                              content: Text(
                                                'Acknowledge failed: $e',
                                              ),
                                            ),
                                          );
                                        }
                                      },
                                      child: const Text(
                                        'Ack',
                                        style: TextStyle(
                                          fontWeight: FontWeight.w700,
                                          fontSize: 12,
                                        ),
                                      ),
                                    ),
                                  TextButton(
                                    style: TextButton.styleFrom(
                                      foregroundColor: Colors.white,
                                      padding: const EdgeInsets.symmetric(
                                        horizontal: 8,
                                        vertical: 4,
                                      ),
                                      minimumSize: Size.zero,
                                      tapTargetSize:
                                          MaterialTapTargetSize.shrinkWrap,
                                    ),
                                    onPressed: () async {
                                      try {
                                        await rt.resolveEmergency(emergencyId);
                                      } catch (e) {
                                        if (!context.mounted) return;
                                        ScaffoldMessenger.of(context)
                                            .showSnackBar(
                                          SnackBar(
                                            content: Text('Resolve failed: $e'),
                                          ),
                                        );
                                      }
                                    },
                                    child: const Text(
                                      'Resolve',
                                      style: TextStyle(
                                        fontWeight: FontWeight.w700,
                                        fontSize: 12,
                                      ),
                                    ),
                                  ),
                                ],
                              ),
                      );
                    },
                  ),
                if (isLeader && rt.lastRegroup != null)
                  _AlertBanner(
                    color: const Color(0xFFD97706),
                    icon: Icons.merge_type,
                    text:
                        rt.lastRegroup!['message']?.toString() ??
                        'Regroup suggested ahead',
                  ),
                if (_waveToast != null)
                  _AlertBanner(
                    color: const Color(0xFF2563EB),
                    icon: Icons.waving_hand_rounded,
                    text: _waveToast!,
                    onDismiss: () => setState(() => _waveToast = null),
                  ),
              ],
            ),
          ),
          RideProgressSheet(
            metrics: metrics,
            targetPeerName: priorityPeer?.displayName,
            waveCooldownSeconds: _waveCooldownSeconds,
            isSelfSeparated: selfCohesion?.isSeparated ?? false,
            onSendWave: priorityPeer == null
                ? null
                : () => _sendWave(priorityPeer.userId),
            onRejoinGroup: _rejoinGroup,
            onTogglePause: _togglePause,
          ),
        ],
      ),
    );
  }
}

class _AlertBanner extends StatelessWidget {
  const _AlertBanner({
    required this.color,
    required this.icon,
    required this.text,
    this.trailing,
    this.onDismiss,
  });

  final Color color;
  final IconData icon;
  final String text;
  final Widget? trailing;
  final VoidCallback? onDismiss;

  @override
  Widget build(BuildContext context) {
    return Container(
      margin: const EdgeInsets.only(bottom: 8),
      padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
      decoration: BoxDecoration(
        color: color.withValues(alpha: 0.94),
        borderRadius: BorderRadius.circular(14),
        boxShadow: const [
          BoxShadow(color: Color(0x22000000), blurRadius: 8, offset: Offset(0, 2)),
        ],
      ),
      child: Row(
        children: [
          Icon(icon, color: Colors.white, size: 18),
          const SizedBox(width: 8),
          Expanded(
            child: Text(
              text,
              style: const TextStyle(
                color: Colors.white,
                fontSize: 13,
                fontWeight: FontWeight.w600,
              ),
            ),
          ),
          if (trailing != null) ...[
            const SizedBox(width: 4),
            trailing!,
          ],
          if (onDismiss != null)
            GestureDetector(
              onTap: onDismiss,
              child: const Icon(Icons.close, color: Colors.white70, size: 18),
            ),
        ],
      ),
    );
  }
}
