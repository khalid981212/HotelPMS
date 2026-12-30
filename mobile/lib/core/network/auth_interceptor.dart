import 'package:dio/dio.dart';

import '../session/auth_tokens.dart';
import '../session/session_events.dart';
import '../session/token_store.dart';
import 'api_paths.dart';
import '../i18n/app_text.dart';

class AuthInterceptor extends QueuedInterceptor {
  AuthInterceptor({
    required TokenStore tokens,
    required SessionEvents events,
    required Dio plainClient,
  })  : _tokens = tokens,
        _events = events,
        _plainClient = plainClient;

  static const requiresAuth = 'requiresAuth';
  static const _retried = 'retried';

  static const _refreshMargin = Duration(seconds: 30);

  final TokenStore _tokens;
  final SessionEvents _events;
  final Dio _plainClient;

  @override
  Future<void> onRequest(RequestOptions options, RequestInterceptorHandler handler) async {
    if (options.extra[requiresAuth] == false) return handler.next(options);

    var tokens = _tokens.current;
    if (tokens != null && _isExpiring(tokens)) {
      try {
        tokens = await _refresh(tokens.refreshToken);
        await _tokens.save(tokens);
      } on DioException catch (e) {
        if (_isRejected(e)) {
          await _tokens.clear();
          _events.expired();
          tokens = null;
        }
      }
    }

    if (tokens != null) options.headers['Authorization'] = 'Bearer ${tokens.accessToken}';
    handler.next(options);
  }

  bool _isExpiring(AuthTokens tokens) =>
      DateTime.now().toUtc().add(_refreshMargin).isAfter(tokens.accessTokenExpiresAt.toUtc());

  static bool _isRejected(DioException e) {
    final status = e.response?.statusCode;
    return status == 400 || status == 401 || status == 403;
  }

  @override
  Future<void> onError(DioException err, ErrorInterceptorHandler handler) async {
    final request = err.requestOptions;
    final isUnauthorized = err.response?.statusCode == 401;

    if (!isUnauthorized || request.extra[requiresAuth] == false || request.extra[_retried] == true) {
      return handler.next(err);
    }

    final current = _tokens.current;
    if (current == null) {
      _events.expired();
      return handler.next(err);
    }

    if (request.headers['Authorization'] != 'Bearer ${current.accessToken}') {
      return _retry(request, current.accessToken, handler);
    }

    final AuthTokens fresh;
    try {
      fresh = await _refresh(current.refreshToken);
    } on DioException catch (e) {
      if (_isRejected(e)) {
        await _tokens.clear();
        _events.expired();
      }
      return handler.next(err);
    }

    await _tokens.save(fresh);
    return _retry(request, fresh.accessToken, handler);
  }

  Future<AuthTokens> _refresh(String refreshToken) async {
    final response = await _plainClient.post<Map<String, dynamic>>(
      ApiPaths.refresh,
      data: {'refreshToken': refreshToken},
    );
    final data = response.data?['data'];
    if (data is! Map<String, dynamic>) {
      throw DioException(requestOptions: response.requestOptions, response: response, message: 'رد تجديد غير صالح'.tr);
    }
    return AuthTokens.fromJson(data);
  }

  // الإعادة بعميل بلا معترض: خطؤها على العميل نفسه ينتظر دور هذا المعالج فلا ينتهي أي منهما
  Future<void> _retry(RequestOptions request, String accessToken, ErrorInterceptorHandler handler) async {
    request.extra[_retried] = true;
    request.headers['Authorization'] = 'Bearer $accessToken';
    try {
      handler.resolve(await _plainClient.fetch<Object?>(request));
    } on DioException catch (e) {
      handler.next(e);
    }
  }
}
