typedef Json = Map<String, dynamic>;

extension JsonRead on Json {
  String str(String key, [String fallback = '']) {
    final v = this[key];
    return v is String ? v : (v == null ? fallback : v.toString());
  }

  String? strOrNull(String key) {
    final v = this[key];
    if (v == null) return null;
    final s = v is String ? v : v.toString();
    return s.isEmpty ? null : s;
  }

  int integer(String key, [int fallback = 0]) {
    final v = this[key];
    if (v is int) return v;
    if (v is num) return v.toInt();
    if (v is String) return int.tryParse(v) ?? fallback;
    return fallback;
  }

  int? intOrNull(String key) {
    final v = this[key];
    if (v is int) return v;
    if (v is num) return v.toInt();
    if (v is String) return int.tryParse(v);
    return null;
  }

  double number(String key, [double fallback = 0]) {
    final v = this[key];
    if (v is num) return v.toDouble();
    if (v is String) return double.tryParse(v) ?? fallback;
    return fallback;
  }

  double? numberOrNull(String key) {
    final v = this[key];
    if (v is num) return v.toDouble();
    if (v is String) return double.tryParse(v);
    return null;
  }

  bool flag(String key, [bool fallback = false]) {
    final v = this[key];
    return v is bool ? v : fallback;
  }

  DateTime? date(String key) {
    final v = this[key];
    return v is String ? DateTime.tryParse(v) : null;
  }

  Json? obj(String key) {
    final v = this[key];
    return v is Map<String, dynamic> ? v : null;
  }

  List<T> listOf<T>(String key, T Function(Json json) map) {
    final v = this[key];
    if (v is! List) return const [];
    return v.whereType<Map<String, dynamic>>().map(map).toList(growable: false);
  }

  List<String> strings(String key) {
    final v = this[key];
    if (v is! List) return const [];
    return v.whereType<String>().toList(growable: false);
  }

  List<int> ints(String key) {
    final v = this[key];
    if (v is! List) return const [];
    return v.whereType<num>().map((n) => n.toInt()).toList(growable: false);
  }
}

/// قائمة من رد يكون مصفوفة مباشرة (data = [...])
List<T> jsonList<T>(Object? data, T Function(Json json) map) {
  if (data is! List) return const [];
  return data.whereType<Map<String, dynamic>>().map(map).toList(growable: false);
}

Json jsonMap(Object? data) => data is Map<String, dynamic> ? data : const {};
