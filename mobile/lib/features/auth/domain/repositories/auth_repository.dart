import '../../../../core/error/result.dart';
import '../entities/user.dart';

abstract interface class AuthRepository {
  /// الحساب المحفوظ على الجهاز إن وُجدت جلسة، أو null للزائر
  Future<Result<User?>> restoreSession();

  Future<Result<User>> login({required String email, required String password});

  Future<Result<User>> register(RegisterParams params);

  Future<Result<User>> me();

  Future<Result<String>> requestPasswordReset(String email);

  Future<Result<String>> resetPassword({required String email, required String code, required String newPassword});

  Future<Result<String>> changePassword({required String current, required String newPassword});

  /// يفك ربط جهاز الإشعارات قبل الخروج
  Future<void> logout({bool allDevices = false, bool localOnly = false});

  /// ربط رمز Firebase بالحساب لتصل إشعارات الحجوزات
  Future<Result<void>> registerDevice({required String token, required String platform});
}
