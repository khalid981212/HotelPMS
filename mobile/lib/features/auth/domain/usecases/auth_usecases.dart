import '../../../../core/error/failure.dart';
import '../../../../core/error/result.dart';
import '../../../../core/utils/arabic_digits.dart';
import '../entities/user.dart';
import '../repositories/auth_repository.dart';
import '../../../../core/i18n/app_text.dart';

class RestoreSessionUseCase {
  const RestoreSessionUseCase(this._repository);
  final AuthRepository _repository;

  Future<Result<User?>> call() => _repository.restoreSession();
}

class RefreshUserUseCase {
  const RefreshUserUseCase(this._repository);
  final AuthRepository _repository;

  Future<Result<User>> call() => _repository.me();
}

class LoginUseCase {
  const LoginUseCase(this._repository);
  final AuthRepository _repository;

  Future<Result<User>> call({required String email, required String password}) =>
      _repository.login(email: email.trim().toLowerCase(), password: ArabicDigits.toLatin(password));
}

class RegisterUseCase {
  const RegisterUseCase(this._repository);
  final AuthRepository _repository;

  Future<Result<User>> call(RegisterParams params) => _repository.register(RegisterParams(
        firstName: params.firstName.trim(),
        lastName: params.lastName.trim(),
        email: params.email.trim().toLowerCase(),
        phone: ArabicDigits.toLatin(params.phone.trim()),
        password: ArabicDigits.toLatin(params.password),
      ));
}

class RequestPasswordResetUseCase {
  const RequestPasswordResetUseCase(this._repository);
  final AuthRepository _repository;

  Future<Result<String>> call(String email) => _repository.requestPasswordReset(email.trim().toLowerCase());
}

class ResetPasswordUseCase {
  const ResetPasswordUseCase(this._repository);
  final AuthRepository _repository;

  Future<Result<String>> call({required String email, required String code, required String newPassword}) {
    final otp = ArabicDigits.toLatin(code.trim());
    if (otp.length != 6) return Future.value(Err(Failure(FailureKind.validation, 'الرمز ٦ أرقام'.tr)));
    return _repository.resetPassword(
      email: email.trim().toLowerCase(),
      code: otp,
      newPassword: ArabicDigits.toLatin(newPassword),
    );
  }
}

class LogoutUseCase {
  const LogoutUseCase(this._repository);
  final AuthRepository _repository;

  Future<void> call({bool allDevices = false, bool localOnly = false}) =>
      _repository.logout(allDevices: allDevices, localOnly: localOnly);
}

class ChangePasswordUseCase {
  const ChangePasswordUseCase(this._repository);
  final AuthRepository _repository;

  Future<Result<String>> call({required String current, required String newPassword}) {
    if (current == newPassword) {
      return Future.value(Err(Failure(FailureKind.validation, 'كلمة المرور الجديدة يجب أن تختلف عن الحالية'.tr)));
    }
    return _repository.changePassword(current: ArabicDigits.toLatin(current), newPassword: ArabicDigits.toLatin(newPassword));
  }
}
