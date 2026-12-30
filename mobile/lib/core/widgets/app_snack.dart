import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

import '../../app/theme/app_colors.dart';

/// رسائل سريعة أسفل الشاشة بأيقونة ولون حسب النوع
abstract final class AppSnack {
  static void success(BuildContext context, String message) =>
      show(ScaffoldMessenger.maybeOf(context), message, Icons.check_circle_rounded, AppColors.primaryDeep);

  static void error(BuildContext context, String message) {
    HapticFeedback.heavyImpact();
    show(ScaffoldMessenger.maybeOf(context), message, Icons.error_rounded, AppColors.danger);
  }

  static void info(BuildContext context, String message) =>
      show(ScaffoldMessenger.maybeOf(context), message, Icons.info_rounded, AppColors.info);

  static void show(
    ScaffoldMessengerState? messenger,
    String message, [
    IconData icon = Icons.info_rounded,
    Color color = AppColors.info,
  ]) {
    messenger
      ?..hideCurrentSnackBar()
      ..showSnackBar(SnackBar(
        backgroundColor: color,
        content: Row(
          children: [
            Icon(icon, color: AppColors.white, size: 20),
            const SizedBox(width: 10),
            Expanded(child: Text(message)),
          ],
        ),
      ));
  }
}
