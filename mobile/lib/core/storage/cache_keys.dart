abstract final class CacheKeys {
  static const String userScope = 'user.';

  static const String homeHotels = 'hotels.home';
  static const String lastSearch = 'stay.last';

  /// حجوزات هذا الجهاز بلا حساب (رقم + بريد) - لا تُحذف بالخروج
  static const String recentReservations = 'stay.recent';

  /// تذاكر الدعم المفتوحة من هذا الجهاز بلا حساب (رقم + بريد)
  static const String supportTickets = 'support.recent';

  static const String currentUser = 'user.me';
}
