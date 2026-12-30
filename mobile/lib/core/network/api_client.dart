import 'package:dio/dio.dart';

import '../error/api_exception.dart';
import '../error/failure.dart';
import 'auth_interceptor.dart';
import '../i18n/app_text.dart';

class ApiResponse {
  const ApiResponse(this.data, this.message);

  final Object? data;
  final String? message;

  Map<String, dynamic> get map => data is Map<String, dynamic> ? data! as Map<String, dynamic> : const {};
  List<dynamic> get list => data is List<dynamic> ? data! as List<dynamic> : const [];
}

class ApiClient {
  ApiClient(this._dio);

  final Dio _dio;

  Future<ApiResponse> get(String path, {Map<String, dynamic>? query, bool auth = true}) =>
      _send(() => _dio.get<Object?>(path, queryParameters: query, options: _options(auth)));

  Future<ApiResponse> post(String path, {Object? body, Map<String, dynamic>? query, bool auth = true}) =>
      _send(() => _dio.post<Object?>(path, data: body, queryParameters: query, options: _options(auth)));

  Future<ApiResponse> put(String path, {Object? body, bool auth = true}) =>
      _send(() => _dio.put<Object?>(path, data: body, options: _options(auth)));

  Future<ApiResponse> delete(String path, {bool auth = true}) =>
      _send(() => _dio.delete<Object?>(path, options: _options(auth)));

  /// طلب بلا اتباع التحويل ولا رمي على الحالة - رابط عودة بوابة الدفع (يتحقق ثم يحوّل)
  Future<void> touch(String pathWithQuery) async {
    try {
      await _dio.get<Object?>(
        pathWithQuery,
        options: Options(
          extra: {AuthInterceptor.requiresAuth: false},
          followRedirects: false,
          validateStatus: (_) => true,
          responseType: ResponseType.plain,
        ),
      );
    } on DioException {
      // الحالة تُقرأ بعده من خدمة الدفع، والمطابقة التلقائية تكمل إن فشل هذا
    }
  }

  Options _options(bool auth) => Options(extra: {AuthInterceptor.requiresAuth: auth});

  Future<ApiResponse> _send(Future<Response<Object?>> Function() request) async {
    try {
      final response = await request();
      return _unwrap(response.data);
    } on DioException catch (e) {
      throw _toException(e);
    }
  }

  ApiResponse _unwrap(Object? body) {
    if (body is Map<String, dynamic> && body.containsKey('statusCode')) {
      return ApiResponse(body['data'], body['message'] as String?);
    }
    return ApiResponse(body, null);
  }

  ApiException _toException(DioException e) {
    final early = switch (e.type) {
      DioExceptionType.connectionTimeout ||
      DioExceptionType.sendTimeout ||
      DioExceptionType.receiveTimeout =>
        ApiException(FailureKind.timeout, 'الاتصال بطيء - حاول مرة أخرى'.tr),
      DioExceptionType.connectionError =>
        ApiException(FailureKind.network, 'تحقق من اتصالك بالإنترنت ثم حاول مرة أخرى'.tr),
      DioExceptionType.badCertificate =>
        ApiException(FailureKind.network, 'تعذّر التحقق من أمان الاتصال بالخادم'.tr),
      DioExceptionType.cancel => ApiException(FailureKind.unknown, 'أُلغي الطلب'.tr),
      _ => null,
    };
    if (early != null) return early;

    final status = e.response?.statusCode;
    final body = e.response?.data;
    final kind = _kindOf(status);

    String? message;
    var fields = const <String, String>{};
    if (body is Map<String, dynamic>) {
      final errors = body['errors'];
      message = errors is String && errors.isNotEmpty ? errors : null;
      final data = body['data'];
      final raw = data is Map<String, dynamic> ? data['fields'] : null;
      if (raw is Map<String, dynamic>) {
        fields = raw.map((name, error) => MapEntry(name, error.toString()));
      }
    }

    return ApiException(kind, message ?? _defaultMessage(kind), statusCode: status, fields: fields);
  }

  static FailureKind _kindOf(int? status) => switch (status) {
        400 || 409 || 422 => FailureKind.validation,
        401 => FailureKind.unauthorized,
        403 => FailureKind.forbidden,
        404 => FailureKind.notFound,
        429 => FailureKind.tooManyRequests,
        null => FailureKind.network,
        final int code when code >= 500 => FailureKind.server,
        _ => FailureKind.unknown,
      };

  static String _defaultMessage(FailureKind kind) => switch (kind) {
        FailureKind.unauthorized => 'سجّل الدخول أولاً'.tr,
        FailureKind.forbidden => 'لا تملك صلاحية لهذا الطلب'.tr,
        FailureKind.notFound => 'المحتوى غير موجود'.tr,
        FailureKind.tooManyRequests => 'محاولات كثيرة - انتظر قليلاً ثم حاول'.tr,
        FailureKind.network => 'تحقق من اتصالك بالإنترنت ثم حاول مرة أخرى'.tr,
        _ => 'حدث خطأ غير متوقع - حاول مرة أخرى'.tr,
      };
}
