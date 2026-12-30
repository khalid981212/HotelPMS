/// تبويبات الشاشة الرئيسية (الشريط السفلي)
enum ShellTab {
  home,
  explore,
  trips,
  account;

  static ShellTab fromName(String? name) => values.firstWhere((t) => t.name == name, orElse: () => home);
}

/// أسماء المسارات - لا تُكتب نصاً في الشاشات
abstract final class Routes {
  static const splash = '/splash';
  static const login = '/login';
  static const register = '/register';
  static const forgotPassword = '/forgot-password';
  static const home = '/';

  static String _seg(String value) => Uri.encodeComponent(value);

  /// تبويب في الشاشة الرئيسية: /?tab=trips
  static String tab(ShellTab tab) => tab == ShellTab.home ? home : '/?tab=${tab.name}';

  /// نتائج الفنادق: /hotels?text=جدة · /hotels?city=الرياض
  static String hotels({String? text, String? city}) {
    final query = <String, String>{
      if (text != null && text.isNotEmpty) 'text': text,
      if (city != null && city.isNotEmpty) 'city': city,
    };
    return Uri(path: '/hotels', queryParameters: query.isEmpty ? null : query).toString();
  }

  static String hotel(String slug) => '/hotel/${_seg(slug)}';
  static const checkout = '/checkout';
  static String reservation(String number) => '/reservation/${_seg(number)}';
  static String paymentResult(String reference) => '/payment-result/${_seg(reference)}';
  static const changePassword = '/account/password';
  static const favorites = '/account/favorites';
  static const loyalty = '/account/loyalty';

  // المساعدة والدعم (بلا حساب أيضاً)
  static const help = '/help';
  static String sitePage(String slug) => '/help/page/${_seg(slug)}';
  static const support = '/support';
  static String supportNewFor(String? reservation) =>
      reservation == null ? supportNew : '$supportNew?reservation=${Uri.encodeComponent(reservation)}';
  static const supportNew = '/support/new';
  static String supportTicket(String number, {String? email}) =>
      '/support/ticket/${_seg(number)}${email == null ? '' : '?email=${Uri.encodeComponent(email)}'}';

  /// شاشة الدخول ثم العودة لـ [from] بعد النجاح
  static String loginFrom(String? from) => from == null ? login : '$login?from=${Uri.encodeComponent(from)}';
  static String registerFrom(String? from) => from == null ? register : '$register?from=${Uri.encodeComponent(from)}';

  /// شاشات الدخول: متاحة بلا حساب، ومن دخل لا يراها
  static const guestOnly = {login, register, forgotPassword};

  /// تحتاج حساباً (الحجز نفسه لا يحتاج)
  static bool isProtected(String location) => location.startsWith('/account/');

  /// وجهة «from» آمنة: مسار داخل التطبيق وليس شاشة دخول
  static String? safeReturn(String? from) {
    if (from == null || !from.startsWith('/') || from.startsWith('//')) return null;
    final path = Uri.tryParse(from)?.path;
    if (path == null || guestOnly.contains(path) || path == splash) return null;
    return from;
  }
}
