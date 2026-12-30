import '../../../../core/error/api_exception.dart';
import '../../../../core/error/failure.dart';
import '../../../../core/error/result.dart';
import '../../../../core/notifications/push_service.dart';
import '../../../../core/session/token_store.dart';
import '../../../../core/storage/cache_keys.dart';
import '../../../../core/storage/local_cache.dart';
import '../../domain/entities/user.dart';
import '../../domain/repositories/auth_repository.dart';
import '../datasources/auth_remote_data_source.dart';
import '../models/user_mapper.dart';
import '../../../../core/i18n/app_text.dart';

class AuthRepositoryImpl implements AuthRepository {
  AuthRepositoryImpl({
    required AuthRemoteDataSource remote,
    required TokenStore tokens,
    required LocalCache cache,
    required PushService push,
  })  : _remote = remote,
        _tokens = tokens,
        _cache = cache,
        _push = push;

  final AuthRemoteDataSource _remote;
  final TokenStore _tokens;
  final LocalCache _cache;
  final PushService _push;

  @override
  Future<Result<User?>> restoreSession() async {
    if (!_tokens.hasSession) return const Ok<User?>(null);

    final cached = _cache.readMap(CacheKeys.currentUser);
    if (cached != null) return Ok<User?>(UserMapper.fromJson(cached));

    final result = await me();
    return switch (result) {
      Ok(:final value) => Ok<User?>(value),
      Err(:final failure) when failure.kind == FailureKind.unauthorized => const Ok<User?>(null),
      Err(:final failure) => Err<User?>(failure),
    };
  }

  @override
  Future<Result<User>> login({required String email, required String password}) => guard(() async {
        final result = await _remote.login(email: email, password: password);
        return _signIn(result);
      });

  @override
  Future<Result<User>> register(RegisterParams params) => guard(() async => _signIn(await _remote.register(params)));

  Future<User> _signIn(AuthResult result) async {
    // التطبيق للضيوف: حساب الموظف يدخل من لوحة الفندق
    if (!result.user.isGuestAccount) {
      await guard(() => _remote.logout(refreshToken: result.tokens.refreshToken));
      throw ApiException(FailureKind.forbidden, 'هذا حساب موظف - ادخل من لوحة تحكم الفندق'.tr);
    }
    await _tokens.save(result.tokens);
    await _cache.write(CacheKeys.currentUser, UserMapper.toJson(result.user));
    return result.user;
  }

  @override
  Future<Result<User>> me() => guard(() async {
        final user = await _remote.me();
        await _cache.write(CacheKeys.currentUser, UserMapper.toJson(user));
        return user;
      });

  @override
  Future<Result<String>> requestPasswordReset(String email) => guard(() => _remote.forgotPassword(email));

  @override
  Future<Result<String>> resetPassword({required String email, required String code, required String newPassword}) =>
      guard(() => _remote.resetPassword(email: email, code: code, newPassword: newPassword));

  @override
  Future<Result<String>> changePassword({required String current, required String newPassword}) => guard(() async {
        final changed = await _remote.changePassword(current: current, newPassword: newPassword);
        await _tokens.save(changed.result.tokens);
        return changed.message;
      });

  @override
  Future<void> logout({bool allDevices = false, bool localOnly = false}) async {
    final tokens = _tokens.current;
    if (!localOnly && tokens != null) {
      // فك ربط الجهاز أولاً (يحتاج رمز الدخول) · فشل الخادم لا يمنع الخروج من الجهاز
      final device = await _push.currentToken();
      if (device != null) await guard(() => _remote.removeDevice(device));
      await guard(() => _remote.logout(refreshToken: tokens.refreshToken, allDevices: allDevices));
    }
    // رمز جديد للحساب القادم على نفس الجهاز
    await _push.deleteToken();
    await _tokens.clear();
    await _cache.clearUserScope();
  }

  @override
  Future<Result<void>> registerDevice({required String token, required String platform}) =>
      guard(() => _remote.registerDevice(token: token, platform: platform));
}
