import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

/// لغات التطبيق - العربية الأصل، والإنجليزية والتركية من assets/i18n (نفس قاموس موقع الحجز)
enum AppLanguage {
  ar('العربية'),
  en('English'),
  tr('Türkçe');

  const AppLanguage(this.label);

  final String label;

  Locale get locale => Locale(name);
  bool get isRtl => this == AppLanguage.ar;

  /// لصيغ intl (التواريخ)
  String get intlLocale => switch (this) { AppLanguage.ar => 'ar', AppLanguage.en => 'en_GB', AppLanguage.tr => 'tr' };

  static AppLanguage parse(String? code) => AppLanguage.values.firstWhere((l) => l.name == code, orElse: () => AppLanguage.ar);
}

/// النصوص: مفتاحها النص العربي نفسه · نص بلا ترجمة يبقى عربياً (لا شيء ينكسر)
abstract final class AppText {
  static AppLanguage language = AppLanguage.ar;

  /// سهم «إلى» بحسب اتجاه اللغة
  static String get arrow => language.isRtl ? '←' : '→';
  static Map<String, String> _texts = const {};

  /// قوالب الجمل («يستقبلكم {0} في قلب {1}...»): وصف المنشأة يُترجم مع أسمائه
  static List<(RegExp, String)> _templates = const [];

  static Future<void> load(AppLanguage lang) async {
    language = lang;
    if (lang == AppLanguage.ar) {
      _texts = const {};
      _templates = const [];
      return;
    }
    try {
      // content.{lang}: أسماء المنشآت والغرف والخطط (نفس ملف موقع الحجز) · {lang}: نصوص التطبيق
      final texts = <String, String>{};
      for (final file in ['content.${lang.name}', lang.name]) {
        final raw = await rootBundle.loadString('assets/i18n/$file.json');
        texts.addAll((jsonDecode(raw) as Map<String, dynamic>).map((k, v) => MapEntry(k, v.toString())));
      }
      _texts = texts;
      _templates = [
        for (final e in texts.entries)
          if (e.value.isNotEmpty && e.key.contains('{0}') && e.key.endsWith('.'))
            (RegExp('^${RegExp.escape(e.key).replaceAllMapped(RegExp(r'\\\{(\d)\\\}'), (m) => '(?<a${m[1]}>.+?)')}\$'), e.value),
      ];
    } on Exception catch (e) {
      debugPrint('AppText: تعذّر تحميل ترجمة ${lang.name} ($e)');
      _texts = const {};
      _templates = const [];
    }
  }

  /// نص من الخدمات (اسم منشأة أو غرفة، وصف، تقييم): كاملاً ثم جملة جملة - وما لا يُعرف يبقى كما كتبه صاحبه
  static String data(String text) {
    if (language == AppLanguage.ar || text.isEmpty) return text;
    final whole = _known(text);
    if (whole != null) return whole;
    if (!text.contains('. ')) return text;
    final parts = text.trim().split(RegExp(r'(?<=\.)\s+')).map(_known).toList();
    return parts.contains(null) ? text : parts.join(' ');
  }

  static String? _known(String text) {
    final value = t(text);
    if (value != text) return value;
    for (final (pattern, template) in _templates) {
      final m = pattern.firstMatch(text);
      if (m == null) continue;
      return template.replaceAllMapped(RegExp(r'\{(\d)\}'), (g) => m.groupNames.contains('a${g[1]}') ? t(m.namedGroup('a${g[1]}')!) : g[0]!);
    }
    return null;
  }

  /// «Riyadh» ← «الرياض»: ما يكتبه الضيف بلغته في البحث
  static String original(String text) {
    final value = text.trim().toLowerCase();
    if (language == AppLanguage.ar || value.isEmpty) return text;
    for (final e in _texts.entries) {
      if (e.value.toLowerCase() == value) return e.key;
    }
    return text;
  }

  static String t(String text) {
    if (language == AppLanguage.ar) return text;
    final value = _texts[text];
    return value == null || value.isEmpty ? text : value;
  }

  /// العدد مع المعدود: بالعربية 1 ليلة · ليلتان · 3-10 ليالٍ · 11+ ليلة · غيرها: المفرد/«المفرد#»
  static String count(int n, String one, String two, String few) {
    if (language != AppLanguage.ar) return '$n ${t(n == 1 ? one : '$one#')}';
    return switch (n) {
      1 => one,
      2 => two,
      >= 3 && <= 10 => '$n $few',
      _ => '$n $one',
    };
  }
}

extension TrText on String {
  /// 'الفنادق'.tr
  String get tr => AppText.t(this);

  /// نص قادم من الخدمات
  String get trData => AppText.data(this);

  /// '{0} بالغ'.trf([2])
  String trf(List<Object?> args) {
    var value = AppText.t(this);
    for (var i = 0; i < args.length; i++) {
      value = value.replaceAll('{$i}', '${args[i] ?? ''}');
    }
    return value;
  }
}
