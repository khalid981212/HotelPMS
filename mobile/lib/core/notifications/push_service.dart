import 'dart:async';

import 'package:firebase_core/firebase_core.dart';
import 'package:firebase_messaging/firebase_messaging.dart';
import 'package:flutter/foundation.dart';

/// إشعار وصل والتطبيق أمامه
class PushMessage {
  const PushMessage({required this.title, required this.body, this.reservation});

  final String title;
  final String body;

  /// رقم الحجز الذي يخصه الإشعار (إن وُجد)
  final String? reservation;
}

/// Firebase Cloud Messaging - بلا google-services.json يبقى معطّلاً بهدوء والتطبيق يعمل عادياً
class PushService {
  bool _available = false;
  String? _initialReservation;
  final _opened = StreamController<String>.broadcast();
  final _foreground = StreamController<PushMessage>.broadcast();

  bool get isAvailable => _available;

  /// ضغط الضيف على إشعار والتطبيق في الخلفية: يعطي رقم الحجز
  Stream<String> get openedReservations => _opened.stream;

  /// إشعار وصل والتطبيق أمامه
  Stream<PushMessage> get foregroundMessages => _foreground.stream;

  // ignore: deprecated_member_use
  Stream<String> get tokenRefresh => _available ? FirebaseMessaging.instance.onTokenRefresh : const Stream.empty();

  Future<void> init() async {
    try {
      await Firebase.initializeApp();
    } catch (e) {
      debugPrint('الإشعارات معطّلة - Firebase غير مُعدّ في هذا البناء: $e');
      return;
    }
    _available = true;

    final messaging = FirebaseMessaging.instance;
    await messaging.setForegroundNotificationPresentationOptions(badge: true, sound: true);

    FirebaseMessaging.onMessage.listen((message) {
      final notification = message.notification;
      if (notification == null) return;
      _foreground.add(PushMessage(
        title: notification.title ?? '',
        body: notification.body ?? '',
        reservation: _reservationOf(message),
      ));
    });

    FirebaseMessaging.onMessageOpenedApp.listen((message) {
      final number = _reservationOf(message);
      if (number != null) _opened.add(number);
    });

    // التطبيق كان مغلقاً وفُتح بالضغط على إشعار
    _initialReservation = _reservationOf(await messaging.getInitialMessage());
  }

  /// الحجز الذي فتح التطبيق - يُقرأ مرة واحدة
  String? takeInitialReservation() {
    final number = _initialReservation;
    _initialReservation = null;
    return number;
  }

  /// يطلب الإذن (Android 13+ / iOS) ثم الرمز
  Future<String?> requestToken() async {
    if (!_available) return null;
    try {
      final settings = await FirebaseMessaging.instance.requestPermission();
      if (settings.authorizationStatus == AuthorizationStatus.denied) return null;
      // ignore: deprecated_member_use
      return await FirebaseMessaging.instance.getToken();
    } on Exception catch (e) {
      debugPrint('تعذّر الحصول على رمز الإشعارات: $e');
      return null;
    }
  }

  Future<String?> currentToken() async {
    if (!_available) return null;
    try {
      // ignore: deprecated_member_use
      return await FirebaseMessaging.instance.getToken();
    } on Exception {
      return null;
    }
  }

  /// عند الخروج: الجهاز لا يستقبل شيئاً حتى يدخل أحد من جديد
  Future<void> deleteToken() async {
    if (!_available) return;
    try {
      // ignore: deprecated_member_use
      await FirebaseMessaging.instance.deleteToken();
    } on Exception catch (e) {
      debugPrint('تعذّر حذف رمز الإشعارات: $e');
    }
  }

  /// خدمة الإشعارات ترسل: type=reservation · number=رقم الحجز
  static String? _reservationOf(RemoteMessage? message) {
    final data = message?.data;
    if (data == null || data['type'] != 'reservation') return null;
    final number = data['number'];
    return number is String && number.isNotEmpty ? number : null;
  }
}
