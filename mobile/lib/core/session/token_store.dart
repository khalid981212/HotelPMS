import 'dart:convert';

import '../storage/secure_store.dart';
import 'auth_tokens.dart';

class TokenStore {
  TokenStore(this._secure);

  static const _key = 'auth.tokens';

  final SecureStore _secure;
  AuthTokens? _current;

  AuthTokens? get current => _current;
  bool get hasSession => _current != null;

  Future<void> load() async {
    final raw = await _secure.read(_key);
    if (raw == null) return;

    try {
      final tokens = AuthTokens.fromJson(jsonDecode(raw) as Map<String, dynamic>);
      if (tokens.isRefreshExpired) {
        await clear();
      } else {
        _current = tokens;
      }
    } on Exception {
      // قيمة تالفة لا تُصلَح - الدخول من جديد أسلم
      await clear();
    }
  }

  Future<void> save(AuthTokens tokens) async {
    _current = tokens;
    await _secure.write(_key, jsonEncode(tokens.toJson()));
  }

  Future<void> clear() async {
    _current = null;
    await _secure.delete(_key);
  }
}
