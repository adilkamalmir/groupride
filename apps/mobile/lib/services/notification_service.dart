import 'package:flutter/foundation.dart';
import 'package:flutter_local_notifications/flutter_local_notifications.dart';

/// Delivers concise, debounced eyes-up local notifications when the app is backgrounded or locked.
class NotificationService {
  NotificationService._();
  static final NotificationService instance = NotificationService._();

  final FlutterLocalNotificationsPlugin _plugin =
      FlutterLocalNotificationsPlugin();
  final Map<String, DateTime> _lastByCategory = {};
  bool _initialized = false;

  Future<void> init() async {
    if (_initialized) return;
    try {
      const android = AndroidInitializationSettings('@mipmap/ic_launcher');
      const darwin = DarwinInitializationSettings(
        requestAlertPermission: true,
        requestBadgePermission: false,
        requestSoundPermission: true,
      );
      await _plugin.initialize(
        const InitializationSettings(android: android, iOS: darwin),
      );
      _initialized = true;
    } catch (e) {
      debugPrint('NotificationService init skipped: $e');
    }
  }

  Future<void> showDebounced({
    required String category,
    required String title,
    required String body,
    Duration cooldown = const Duration(seconds: 15),
  }) async {
    final now = DateTime.now();
    final prev = _lastByCategory[category];
    if (prev != null && now.difference(prev) < cooldown) return;
    _lastByCategory[category] = now;

    if (!_initialized) return;
    try {
      const details = NotificationDetails(
        android: AndroidNotificationDetails(
          'groupride_alerts',
          'GroupRide Cohesion Alerts',
          importance: Importance.high,
          priority: Priority.high,
        ),
        iOS: DarwinNotificationDetails(presentAlert: true, presentSound: true),
      );
      await _plugin.show(category.hashCode & 0x7fffffff, title, body, details);
    } catch (e) {
      debugPrint('NotificationService show failed: $e');
    }
  }
}
