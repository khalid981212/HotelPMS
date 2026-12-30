import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:nuzul_app/core/session/auth_tokens.dart';
import 'package:nuzul_app/core/storage/secure_store.dart';

class MemoryStore implements SecureStore {
  final values = <String, String>{};

  @override
  Future<String?> read(String key) async => values[key];

  @override
  Future<void> write(String key, String value) async => values[key] = value;

  @override
  Future<void> delete(String key) async => values.remove(key);

  @override
  Future<void> wipe() async => values.clear();
}

/// خادم في الذاكرة: يسجل الطلبات ويعيد (الحالة، الجسم)
class FakeServer implements HttpClientAdapter {
  FakeServer(this.reply);

  final Future<(int, Object?)> Function(RequestOptions request) reply;
  final requests = <RequestOptions>[];

  @override
  Future<ResponseBody> fetch(RequestOptions options, Stream<Uint8List>? body, Future<void>? cancel) async {
    requests.add(options);
    final (status, data) = await reply(options);
    return ResponseBody.fromString(
      jsonEncode(data),
      status,
      headers: {
        Headers.contentTypeHeader: [Headers.jsonContentType],
      },
    );
  }

  @override
  void close({bool force = false}) {}
}

AuthTokens tokens(String name, {Duration expiresIn = const Duration(minutes: 15)}) => AuthTokens(
      accessToken: 'access-$name',
      accessTokenExpiresAt: DateTime.now().toUtc().add(expiresIn),
      refreshToken: 'refresh-$name',
      refreshTokenExpiresAt: DateTime.now().toUtc().add(const Duration(days: 30)),
    );
