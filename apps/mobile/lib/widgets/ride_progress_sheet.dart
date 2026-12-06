import 'package:flutter/material.dart';

import '../models/models.dart';

class RideProgressSheet extends StatelessWidget {
  const RideProgressSheet({
    super.key,
    required this.metrics,
    this.targetPeerName,
    this.waveCooldownSeconds = 0,
    this.isSelfSeparated = false,
    this.onSendWave,
    this.onRejoinGroup,
    required this.onTogglePause,
  });

  final RideProgressMetrics metrics;
  final String? targetPeerName;
  final int waveCooldownSeconds;
  final bool isSelfSeparated;
  final VoidCallback? onSendWave;
  final VoidCallback? onRejoinGroup;
  final VoidCallback onTogglePause;

  @override
  Widget build(BuildContext context) {
    final completedStr = metrics.distanceCompletedKm.toStringAsFixed(1);
    final total = metrics.totalRouteKm;
    final pct = metrics.completionPercent;
    final remaining = metrics.distanceRemainingKm;
    final avgStr = metrics.averageSpeedKmh.toStringAsFixed(1);
    final movingStr = _formatMovingTime(metrics.movingTimeSeconds.round());

    return DraggableScrollableSheet(
      initialChildSize: 0.44,
      minChildSize: 0.16,
      maxChildSize: 0.58,
      builder: (context, scrollController) {
        return Container(
          decoration: const BoxDecoration(
            color: Colors.white,
            borderRadius: BorderRadius.vertical(top: Radius.circular(28)),
            boxShadow: [
              BoxShadow(
                color: Color(0x1F000000),
                blurRadius: 18,
                offset: Offset(0, -4),
              ),
            ],
          ),
          child: ListView(
            controller: scrollController,
            padding: const EdgeInsets.fromLTRB(22, 10, 22, 22),
            children: [
              Center(
                child: Container(
                  width: 36,
                  height: 4,
                  margin: const EdgeInsets.only(bottom: 14),
                  decoration: BoxDecoration(
                    color: const Color(0xFFCBD5E1),
                    borderRadius: BorderRadius.circular(2),
                  ),
                ),
              ),
              Row(
                crossAxisAlignment: CrossAxisAlignment.baseline,
                textBaseline: TextBaseline.alphabetic,
                children: [
                  Text(
                    completedStr,
                    style: const TextStyle(
                      fontSize: 40,
                      fontWeight: FontWeight.w700,
                      color: Color(0xFF0F172A),
                      letterSpacing: -1,
                    ),
                  ),
                  const SizedBox(width: 8),
                  const Text(
                    'km completed',
                    style: TextStyle(
                      fontSize: 16,
                      color: Color(0xFF64748B),
                      fontWeight: FontWeight.w500,
                    ),
                  ),
                ],
              ),
              if (total != null && total > 0 && pct != null) ...[
                const SizedBox(height: 12),
                ClipRRect(
                  borderRadius: BorderRadius.circular(6),
                  child: LinearProgressIndicator(
                    value: (pct / 100.0).clamp(0.0, 1.0),
                    minHeight: 7,
                    backgroundColor: const Color(0xFFE2E8F0),
                    valueColor:
                        const AlwaysStoppedAnimation<Color>(Color(0xFF2563EB)),
                  ),
                ),
                const SizedBox(height: 6),
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Text(
                      '$completedStr of ${total.toStringAsFixed(1)} km',
                      style: const TextStyle(
                        fontSize: 13,
                        color: Color(0xFF475569),
                      ),
                    ),
                    Text(
                      '$pct%',
                      style: const TextStyle(
                        fontSize: 13,
                        color: Color(0xFF475569),
                        fontWeight: FontWeight.w600,
                      ),
                    ),
                  ],
                ),
              ],
              const SizedBox(height: 16),
              Row(
                children: [
                  Expanded(
                    child: _MetricTile(
                      value: avgStr,
                      label: 'km/h average',
                    ),
                  ),
                  Expanded(
                    child: _MetricTile(
                      value: movingStr,
                      label: 'Moving time',
                    ),
                  ),
                  Expanded(
                    child: _MetricTile(
                      value: remaining != null
                          ? remaining.toStringAsFixed(1)
                          : '—',
                      label: 'km remaining',
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 18),
              Row(
                children: [
                  Expanded(
                    child: isSelfSeparated && onRejoinGroup != null
                        ? FilledButton.icon(
                            onPressed: onRejoinGroup,
                            style: FilledButton.styleFrom(
                              backgroundColor: const Color(0xFFEF4444),
                              foregroundColor: Colors.white,
                              padding: const EdgeInsets.symmetric(vertical: 15),
                              shape: RoundedRectangleBorder(
                                borderRadius: BorderRadius.circular(28),
                              ),
                            ),
                            icon: const Icon(Icons.directions),
                            label: const Text(
                              'Rejoin Group',
                              style: TextStyle(
                                fontSize: 15,
                                fontWeight: FontWeight.w600,
                              ),
                            ),
                          )
                        : FilledButton.tonalIcon(
                            onPressed:
                                (waveCooldownSeconds > 0 || onSendWave == null)
                                    ? null
                                    : onSendWave,
                            style: FilledButton.styleFrom(
                              backgroundColor: const Color(0xFFEFF4FF),
                              foregroundColor: const Color(0xFF1E3A8A),
                              padding: const EdgeInsets.symmetric(vertical: 15),
                              shape: RoundedRectangleBorder(
                                borderRadius: BorderRadius.circular(28),
                              ),
                            ),
                            icon: const Icon(
                              Icons.waving_hand_rounded,
                              color: Color(0xFF2563EB),
                            ),
                            label: Text(
                              _waveLabel(),
                              overflow: TextOverflow.ellipsis,
                              style: const TextStyle(
                                fontSize: 15,
                                fontWeight: FontWeight.w600,
                              ),
                            ),
                          ),
                  ),
                  const SizedBox(width: 12),
                  SizedBox(
                    width: 54,
                    height: 54,
                    child: FloatingActionButton(
                      heroTag: 'pause_resume_fab',
                      elevation: 0,
                      backgroundColor: const Color(0xFF2563EB),
                      foregroundColor: Colors.white,
                      shape: const CircleBorder(),
                      onPressed: onTogglePause,
                      tooltip: metrics.isPaused ? 'Resume' : 'Pause',
                      child: Icon(
                        metrics.isPaused
                            ? Icons.play_arrow_rounded
                            : Icons.pause_rounded,
                        size: 28,
                      ),
                    ),
                  ),
                ],
              ),
            ],
          ),
        );
      },
    );
  }

  String _waveLabel() {
    if (waveCooldownSeconds > 0) return 'Wave sent (${waveCooldownSeconds}s)';
    if (targetPeerName != null && targetPeerName!.trim().isNotEmpty) {
      final first = targetPeerName!.trim().split(' ').first;
      return 'Send $first a wave';
    }
    return 'Send group a wave';
  }

  static String _formatMovingTime(int totalSeconds) {
    final mins = totalSeconds ~/ 60;
    final secs = totalSeconds % 60;
    return '${mins.toString().padLeft(2, '0')}:${secs.toString().padLeft(2, '0')}';
  }
}

class _MetricTile extends StatelessWidget {
  const _MetricTile({required this.value, required this.label});
  final String value;
  final String label;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(
          value,
          style: const TextStyle(
            fontSize: 20,
            fontWeight: FontWeight.w700,
            color: Color(0xFF0F172A),
          ),
        ),
        const SizedBox(height: 2),
        Text(
          label,
          style: const TextStyle(
            fontSize: 12,
            color: Color(0xFF64748B),
          ),
        ),
      ],
    );
  }
}
