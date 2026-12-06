import 'package:flutter/material.dart';
import 'package:url_launcher/url_launcher.dart';

class NeedHelpSheet extends StatelessWidget {
  const NeedHelpSheet({
    super.key,
    required this.currentStatus,
    required this.onSetStatus,
    required this.onTriggerNeedHelp,
  });

  final String currentStatus;
  final void Function(String status) onSetStatus;
  final void Function(String type) onTriggerNeedHelp;

  Future<void> _callEmergencyServices() async {
    final uri = Uri.parse('tel:911');
    if (await canLaunchUrl(uri)) {
      await launchUrl(uri);
    }
  }

  @override
  Widget build(BuildContext context) {
    return SafeArea(
      child: Padding(
        padding: const EdgeInsets.fromLTRB(20, 16, 20, 24),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            const Text(
              'Rider status & peer assistance',
              style: TextStyle(fontSize: 18, fontWeight: FontWeight.w700),
            ),
            const SizedBox(height: 12),
            Wrap(
              spacing: 8,
              runSpacing: 8,
              children: [
                for (final st in ['Riding', 'Stopped', 'FuelNeeded'])
                  ChoiceChip(
                    label: Text(st == 'FuelNeeded' ? 'Low Fuel' : st),
                    selected: currentStatus == st,
                    onSelected: (_) {
                      onSetStatus(st);
                      Navigator.pop(context);
                    },
                  ),
              ],
            ),
            const SizedBox(height: 16),
            Container(
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(
                color: const Color(0xFFFEF2F2),
                borderRadius: BorderRadius.circular(12),
                border: Border.all(color: const Color(0xFFFECACA)),
              ),
              child: const Text(
                'GroupRide is a peer group-ride companion and is NOT a replacement for 911 or official emergency services. Location updates depend on cellular coverage and device battery.',
                style: TextStyle(
                  fontSize: 12.5,
                  color: Color(0xFF991B1B),
                  height: 1.35,
                ),
              ),
            ),
            const SizedBox(height: 14),
            FilledButton.icon(
              onPressed: () {
                Navigator.pop(context);
                onTriggerNeedHelp('Mechanical');
              },
              style: FilledButton.styleFrom(
                backgroundColor: const Color(0xFFEF4444),
                foregroundColor: Colors.white,
                padding: const EdgeInsets.symmetric(vertical: 14),
              ),
              icon: const Icon(Icons.warning_amber_rounded),
              label: const Text('Alert Group: Need Help'),
            ),
            const SizedBox(height: 8),
            OutlinedButton.icon(
              onPressed: _callEmergencyServices,
              style: OutlinedButton.styleFrom(
                foregroundColor: const Color(0xFFB91C1C),
                side: const BorderSide(color: Color(0xFFFCA5A5)),
                padding: const EdgeInsets.symmetric(vertical: 12),
              ),
              icon: const Icon(Icons.phone_in_talk),
              label: const Text('Call Emergency Services (911)'),
            ),
          ],
        ),
      ),
    );
  }
}
