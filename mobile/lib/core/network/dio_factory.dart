import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';

import '../config/env.dart';
import '../session/session_events.dart';
import '../session/token_store.dart';
import 'auth_interceptor.dart';

/// يبني عميل الشبكة بإعداداته وحمايته في مكان واحد
abstract final class DioFactory {
  static BaseOptions _options() => BaseOptions(
        baseUrl: Env.apiBaseUrl,
        connectTimeout: Env.connectTimeout,
        receiveTimeout: Env.receiveTimeout,
        sendTimeout: Env.receiveTimeout,
        responseType: ResponseType.json,
        listFormat: ListFormat.multi,
        headers: {'Accept': 'application/json', 'Accept-Language': 'ar'},
      );

  static Dio create({required TokenStore tokens, required SessionEvents events}) {
    final dio = Dio(_options());

    final auth = AuthInterceptor(tokens: tokens, events: events, plainClient: Dio(_options()));
    dio.interceptors.add(auth);

    if (kDebugMode) {
      dio.interceptors.add(LogInterceptor(
        requestHeader: false,
        requestBody: false,
        responseHeader: false,
        responseBody: false,
        logPrint: (line) => debugPrint(line.toString()),
      ));
    }

    return dio;
  }
}
