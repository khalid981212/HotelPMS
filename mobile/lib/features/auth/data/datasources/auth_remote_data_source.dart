import '../../../../core/network/api_client.dart';
import '../../../../core/network/api_paths.dart';
import '../../../../core/session/auth_tokens.dart';
import '../../../../core/utils/json.dart';
import '../../domain/entities/user.dart';
import '../models/user_mapper.dart';
import '../../../../core/i18n/app_text.dart';

/// رد الدخول والتسجيل: الرموز وبيانات الحساب معاً
typedef AuthResult = ({AuthTokens tokens, User user});

class AuthRemoteDataSource {
  const AuthRemoteDataSource(this._api);

  static const _device = 'تطبيق نُزُل';

  final ApiClient _api;

  Future<AuthResult> login({required String email, required String password}) async {
    final response = await _api.post(
      ApiPaths.login,
      auth: false,
      body: {'email': email, 'password': password, 'deviceName': _device},
    );
    return _authResult(response.map);
  }

  Future<AuthResult> register(RegisterParams params) async {
    final response = await _api.post(
      ApiPaths.register,
      auth: false,
      body: {
        'firstName': params.firstName,
        'lastName': params.lastName.isEmpty ? null : params.lastName,
        'email': params.email,
        'phone': params.phone,
        'password': params.password,
        'deviceName': _device,
      },
    );
    return _authResult(response.map);
  }

  Future<User> me() async => UserMapper.fromJson((await _api.get(ApiPaths.me)).map);

  Future<String> forgotPassword(String email) async =>
      (await _api.post(ApiPaths.forgotPassword, auth: false, body: {'email': email})).message ??
      'أرسلنا رمز الاسترجاع إلى بريدك'.tr;

  Future<String> resetPassword({required String email, required String code, required String newPassword}) async =>
      (await _api.post(
        ApiPaths.resetPassword,
        auth: false,
        body: {'email': email, 'code': code, 'newPassword': newPassword},
      ))
          .message ??
      'تم تغيير كلمة المرور'.tr;

  Future<({AuthResult result, String message})> changePassword({required String current, required String newPassword}) async {
    final response = await _api.post(ApiPaths.changePassword, body: {
      'currentPassword': current,
      'newPassword': newPassword,
      'deviceName': _device,
    });
    return (result: _authResult(response.map), message: response.message ?? 'تم تغيير كلمة المرور'.tr);
  }

  Future<void> registerDevice({required String token, required String platform}) =>
      _api.post(ApiPaths.devices, body: {'token': token, 'platform': platform});

  Future<void> removeDevice(String token) => _api.post(ApiPaths.removeDevice, body: {'token': token});

  Future<void> logout({required String refreshToken, bool allDevices = false}) =>
      _api.post(ApiPaths.logout, query: {'allDevices': allDevices}, body: {'refreshToken': refreshToken});

  static AuthResult _authResult(Json json) => (
        tokens: AuthTokens.fromJson(json),
        user: UserMapper.fromJson(json.obj('user') ?? const {}),
      );
}
