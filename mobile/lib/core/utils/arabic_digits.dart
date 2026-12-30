abstract final class ArabicDigits {
  static const _arabic = '٠١٢٣٤٥٦٧٨٩';
  static const _persian = '۰۱۲۳۴۵۶۷۸۹';

  static String toLatin(String input) {
    final out = StringBuffer();
    for (final char in input.split('')) {
      final a = _arabic.indexOf(char);
      final p = _persian.indexOf(char);
      out.write(a >= 0 ? a : (p >= 0 ? p : char));
    }
    return out.toString();
  }
}
