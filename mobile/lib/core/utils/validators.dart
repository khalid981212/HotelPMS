import 'arabic_digits.dart';
import '../i18n/app_text.dart';

abstract final class Validators {
  static final _email = RegExp(r'^[^\s@]+@[^\s@]+\.[^\s@]{2,}$');
  static final _hasDigit = RegExp(r'\d');
  static final _phone = RegExp(r'^\+?\d{8,15}$');

  static String? required(String? value, String message) =>
      (value == null || value.trim().isEmpty) ? message : null;

  static String? email(String? value) {
    final v = value?.trim() ?? '';
    if (v.isEmpty) return 'اكتب البريد الإلكتروني'.tr;
    if (!_email.hasMatch(v)) return 'اكتب بريداً إلكترونياً صحيحاً'.tr;
    return null;
  }

  static String? name(String? value, {String label = 'الاسم'}) {
    label = label.tr;
    final v = value?.trim() ?? '';
    if (v.isEmpty) return 'اكتب {0}'.trf([label]);
    if (v.length < 2) return '{0} قصير جداً'.trf([label]);
    return null;
  }

  static String normalizePhone(String value) =>
      ArabicDigits.toLatin(value).replaceAll(RegExp(r'[^\d+]'), '').replaceFirst(RegExp(r'^00'), '+');

  static String? phone(String? value) {
    final v = normalizePhone(value ?? '');
    if (v.isEmpty) return 'رقم الجوال مطلوب'.tr;
    return _phone.hasMatch(v) ? null : 'رقم غير صحيح - مثال: 05xxxxxxxx أو مع رمز الدولة'.tr;
  }

  /// نفس سياسة خدمة الحسابات: 8 أحرف وفيها رقم
  static String? password(String? value) {
    final v = ArabicDigits.toLatin(value ?? '');
    if (v.isEmpty) return 'اكتب كلمة المرور'.tr;
    if (v.length < 8) return '8 أحرف على الأقل'.tr;
    if (!_hasDigit.hasMatch(v)) return 'أضف رقماً واحداً على الأقل'.tr;
    return null;
  }

  static String? loginPassword(String? value) => (value == null || value.isEmpty) ? 'اكتب كلمة المرور'.tr : null;

  static String? Function(String?) confirmPassword(String Function() original) =>
      (value) => value != original() ? 'كلمتا المرور غير متطابقتين'.tr : null;

  static String? otp(String? value) {
    final v = ArabicDigits.toLatin(value?.trim() ?? '');
    if (v.length != 6 || int.tryParse(v) == null) return 'الرمز 6 أرقام'.tr;
    return null;
  }
}
