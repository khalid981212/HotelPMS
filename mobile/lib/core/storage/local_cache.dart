import 'dart:convert';

import 'package:flutter/foundation.dart';
import 'package:hive_ce_flutter/hive_ce_flutter.dart';

import 'cache_keys.dart';
import 'secure_store.dart';

class LocalCache {
  static const _dataBox = 'nuzul_cache';
  static const _metaBox = 'nuzul_meta';
  static const _cipherKey = 'cache.cipher';
  static const _installedFlag = 'installed';

  late Box<String> _box;

  Future<void> init(SecureStore secure) async {
    await Hive.initFlutter();

    final meta = await Hive.openBox<String>(_metaBox);
    if (meta.get(_installedFlag) == null) {
      await secure.wipe();
      await meta.put(_installedFlag, DateTime.now().toIso8601String());
    }

    final cipher = HiveAesCipher(await _cipherKeyFrom(secure));
    try {
      _box = await Hive.openBox<String>(_dataBox, encryptionCipher: cipher);
    } on Exception catch (e) {
      debugPrint('LocalCache: إعادة إنشاء الكاش ($e)');
      await Hive.deleteBoxFromDisk(_dataBox);
      _box = await Hive.openBox<String>(_dataBox, encryptionCipher: cipher);
    }
  }

  Future<List<int>> _cipherKeyFrom(SecureStore secure) async {
    final stored = await secure.read(_cipherKey);
    if (stored != null) return base64Url.decode(stored);

    final key = Hive.generateSecureKey();
    await secure.write(_cipherKey, base64UrlEncode(key));
    return key;
  }

  Future<void> write(String key, Object? value) => _box.put(
        key,
        jsonEncode({'at': DateTime.now().toUtc().toIso8601String(), 'v': value}),
      );

  Object? read(String key, {Duration? maxAge}) {
    final raw = _box.get(key);
    if (raw == null) return null;

    try {
      final entry = jsonDecode(raw) as Map<String, dynamic>;
      if (maxAge != null) {
        final savedAt = DateTime.parse(entry['at'] as String);
        if (DateTime.now().toUtc().difference(savedAt) > maxAge) return null;
      }
      return entry['v'];
    } on FormatException {
      return null;
    }
  }

  Map<String, dynamic>? readMap(String key, {Duration? maxAge}) {
    final value = read(key, maxAge: maxAge);
    return value is Map<String, dynamic> ? value : null;
  }

  Future<void> remove(String key) => _box.delete(key);

  Future<void> clearUserScope() async {
    final keys = _box.keys.whereType<String>().where((k) => k.startsWith(CacheKeys.userScope)).toList();
    await _box.deleteAll(keys);
  }
}
