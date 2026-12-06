import 'package:flutter/material.dart';

import '../theme.dart';

/// Circular letter avatar for a rider on the map (first letter of first name).
class RiderLetterMarker extends StatelessWidget {
  const RiderLetterMarker({
    super.key,
    required this.displayName,
    required this.status,
    this.role,
    this.showName = true,
    this.isOffline = false,
    this.isSelf = false,
  });

  final String displayName;
  final String status;
  final String? role;
  final bool showName;
  final bool isOffline;
  final bool isSelf;

  static String initialFor(String displayName) {
    final first = displayName.trim().split(RegExp(r'\s+')).firstWhere(
          (p) => p.isNotEmpty,
          orElse: () => '?',
        );
    if (first.isEmpty) return '?';
    return first.substring(0, 1).toUpperCase();
  }

  @override
  Widget build(BuildContext context) {
    final color = isOffline ? const Color(0xFFEF4444) : AppTheme.statusColor(status);
    final letter = initialFor(displayName);
    final firstName = displayName.trim().isEmpty
        ? 'Rider'
        : displayName.trim().split(RegExp(r'\s+')).first;
    final isLead = (role ?? '').toLowerCase() == 'leader';
    final isSweep = (role ?? '').toLowerCase() == 'sweep';
    final isPaused = status.toLowerCase() == 'paused';

    if (isSelf) {
      return Container(
        width: 26,
        height: 26,
        decoration: BoxDecoration(
          color: const Color(0xFF2563EB).withValues(alpha: 0.24),
          shape: BoxShape.circle,
        ),
        alignment: Alignment.center,
        child: Container(
          width: 14,
          height: 14,
          decoration: BoxDecoration(
            color: const Color(0xFF2563EB),
            shape: BoxShape.circle,
            border: Border.all(color: Colors.white, width: 2.5),
          ),
        ),
      );
    }

    return Opacity(
      opacity: isOffline ? 0.72 : 1.0,
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Stack(
            clipBehavior: Clip.none,
            children: [
              Container(
                width: 34,
                height: 34,
                decoration: BoxDecoration(
                  color: color,
                  shape: BoxShape.circle,
                  border: Border.all(color: Colors.white, width: 2),
                  boxShadow: const [
                    BoxShadow(
                      color: Color(0x55000000),
                      blurRadius: 4,
                      offset: Offset(0, 1),
                    ),
                  ],
                ),
                alignment: Alignment.center,
                child: Text(
                  letter,
                  style: const TextStyle(
                    color: Colors.white,
                    fontSize: 15,
                    fontWeight: FontWeight.w800,
                    height: 1,
                  ),
                ),
              ),
              if (isLead || isSweep)
                Positioned(
                  right: -2,
                  top: -2,
                  child: Container(
                    width: 14,
                    height: 14,
                    decoration: BoxDecoration(
                      color: isLead ? AppTheme.signal : const Color(0xFF475569),
                      shape: BoxShape.circle,
                    ),
                    child: Icon(
                      isLead ? Icons.star : Icons.shield,
                      size: 9,
                      color: Colors.white,
                    ),
                  ),
                ),
              if (isPaused || isOffline)
                Positioned(
                  left: -2,
                  bottom: -2,
                  child: Container(
                    width: 14,
                    height: 14,
                    decoration: BoxDecoration(
                      color: isOffline ? const Color(0xFFEF4444) : const Color(0xFFF59E0B),
                      shape: BoxShape.circle,
                      border: Border.all(color: Colors.white, width: 1),
                    ),
                    child: Icon(
                      isOffline ? Icons.signal_wifi_off : Icons.pause,
                      size: 8,
                      color: Colors.white,
                    ),
                  ),
                ),
            ],
          ),
          if (showName) ...[
            const SizedBox(height: 2),
            Text(
              firstName,
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
              style: TextStyle(
                color: const Color(0xFF0F172A),
                fontSize: 10,
                fontWeight: FontWeight.w700,
              ),
            ),
          ],
        ],
      ),
    );
  }
}
