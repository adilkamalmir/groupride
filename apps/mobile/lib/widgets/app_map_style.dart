import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:latlong2/latlong.dart';

/// Minimalist light map look + Green/Yellow/Red pack-ribbon styling.
class AppMapStyle {
  AppMapStyle._();

  static const tileUrl =
      'https://basemaps.cartocdn.com/light_all/{z}/{x}/{y}@2x.png';
  static const osmFallbackUrl =
      'https://tile.openstreetmap.org/{z}/{x}/{y}.png';
  static const userAgent = 'com.groupride.mobile';

  static const routeBlue = Color(0xFF2563EB);
  static const routeRemaining = Color(0xFF64748B);
  static const routeOutline = Color(0xFFFFFFFF);
  static const packGreen = Color(0xFF22C55E);
  static const packYellow = Color(0xFFF59E0B);
  static const packRed = Color(0xFFEF4444);
  static const startPin = Color(0xFF34A853);
  static const endPin = Color(0xFF1E293B);

  static Color cohesionColor(String level) {
    switch (level.toLowerCase()) {
      case 'green':
        return packGreen;
      case 'yellow':
        return packYellow;
      case 'red':
        return packRed;
      default:
        return routeBlue;
    }
  }

  static TileLayer tileLayer() => TileLayer(
        urlTemplate: tileUrl,
        fallbackUrl: osmFallbackUrl,
        userAgentPackageName: userAgent,
        maxNativeZoom: 19,
      );

  static List<Polyline> routePolylines(
    List<LatLng> points, {
    double width = 5,
    bool dashed = false,
    Color color = routeBlue,
  }) {
    if (points.length < 2) return const [];
    return [
      Polyline(
        points: points,
        color: routeOutline.withValues(alpha: 0.92),
        strokeWidth: width + 3,
        pattern: dashed
            ? const StrokePattern.dotted(spacingFactor: 1.8)
            : const StrokePattern.solid(),
      ),
      Polyline(
        points: points,
        color: color,
        strokeWidth: width,
        pattern: dashed
            ? StrokePattern.dashed(segments: const [10, 8])
            : const StrokePattern.solid(),
      ),
    ];
  }

  static List<Polyline> packRibbonPolylines(
    List<LatLng> points,
    String level, {
    double width = 7,
  }) {
    if (points.length < 2) return const [];
    final color = cohesionColor(level);
    return [
      Polyline(
        points: points,
        color: color.withValues(alpha: 0.28),
        strokeWidth: width + 8,
      ),
      Polyline(
        points: points,
        color: color,
        strokeWidth: width,
      ),
    ];
  }

  static Marker startRingMarker(LatLng point) => Marker(
        point: point,
        width: 18,
        height: 18,
        child: Container(
          decoration: BoxDecoration(
            color: Colors.white,
            shape: BoxShape.circle,
            border: Border.all(color: const Color(0xFF475569), width: 2.5),
            boxShadow: const [
              BoxShadow(color: Color(0x33000000), blurRadius: 4),
            ],
          ),
        ),
      );

  static Marker finishFlagMarker(LatLng point) => Marker(
        point: point,
        width: 32,
        height: 32,
        child: Container(
          decoration: BoxDecoration(
            color: Colors.white,
            shape: BoxShape.circle,
            border: Border.all(color: endPin, width: 1.5),
            boxShadow: const [
              BoxShadow(color: Color(0x33000000), blurRadius: 6),
            ],
          ),
          child: const Icon(Icons.sports_score, color: endPin, size: 18),
        ),
      );

  static Marker pin({
    required LatLng point,
    required Color color,
    required IconData icon,
    double size = 40,
  }) {
    return Marker(
      point: point,
      width: size,
      height: size,
      child: Container(
        decoration: BoxDecoration(
          color: color,
          shape: BoxShape.circle,
          border: Border.all(color: Colors.white, width: 2.5),
          boxShadow: const [
            BoxShadow(
              color: Color(0x55000000),
              blurRadius: 6,
              offset: Offset(0, 2),
            ),
          ],
        ),
        child: Icon(icon, color: Colors.white, size: size * 0.45),
      ),
    );
  }
}
