import 'package:flutter/foundation.dart';

/// عنوان البوابة (YARP) - كل الخدمات خلفها
/// المحاكي: 10.0.2.2 = جهازك · جهاز حقيقي: --dart-define=API_BASE_URL=http://192.168.x.x:5000
abstract final class Env {
  static const String apiBaseUrl = String.fromEnvironment(
    'API_BASE_URL',
    defaultValue: 'http://10.0.2.2:5000',
  );

  /// رابط موقع الحجز (المشاركة وفتح الحجز في المتصفح)
  static const String siteUrl = String.fromEnvironment('SITE_URL', defaultValue: 'http://10.0.2.2:5300');

  static const Duration connectTimeout = Duration(seconds: 15);
  static const Duration receiveTimeout = Duration(seconds: 30);

  static void assertSecure() {
    if (kReleaseMode && !apiBaseUrl.startsWith('https://')) {
      throw StateError('API_BASE_URL يجب أن يبدأ بـ https:// في نسخة الإصدار');
    }
  }
}
