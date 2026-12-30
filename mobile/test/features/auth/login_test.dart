import 'package:flutter_test/flutter_test.dart';
import 'package:nuzul_app/core/error/failure.dart';
import 'package:nuzul_app/core/error/result.dart';
import 'package:nuzul_app/core/session/session_events.dart';
import 'package:nuzul_app/core/utils/submit_status.dart';
import 'package:nuzul_app/features/auth/domain/entities/user.dart';
import 'package:nuzul_app/features/auth/domain/repositories/auth_repository.dart';
import 'package:nuzul_app/features/auth/domain/usecases/auth_usecases.dart';
import 'package:nuzul_app/features/auth/presentation/cubit/auth_form_cubits.dart';
import 'package:nuzul_app/features/auth/presentation/cubit/session_cubit.dart';

class FakeAuth extends Fake implements AuthRepository {
  Result<User> loginResult = const Ok(guest);
  Result<User?> restored = const Ok(null);
  (String, String)? sent;
  bool? localOnly;

  @override
  Future<Result<User>> login({required String email, required String password}) async {
    sent = (email, password);
    return loginResult;
  }

  @override
  Future<Result<User?>> restoreSession() async => restored;

  @override
  Future<Result<User>> me() async => const Ok(guest);

  @override
  Future<void> logout({bool allDevices = false, bool localOnly = false}) async => this.localOnly = localOnly;
}

const guest = User(id: '1', email: 'guest@mail.com', firstName: 'Sara', fullName: 'Sara Ali', roles: ['Customer']);

void main() {
  late FakeAuth auth;
  late SessionEvents events;
  late SessionCubit session;
  late LoginCubit login;

  setUp(() {
    auth = FakeAuth();
    events = SessionEvents();
    session = SessionCubit(
      restoreSession: RestoreSessionUseCase(auth),
      refreshUser: RefreshUserUseCase(auth),
      logout: LogoutUseCase(auth),
      events: events,
    );
    login = LoginCubit(LoginUseCase(auth), session);
  });

  tearDown(() async {
    await login.close();
    await session.close();
  });

  test('sign-in normalizes the e-mail and Arabic digits, then opens the session', () async {
    await login.submit(email: ' Guest@Mail.com ', password: 'Pass٠١٢٣');

    expect(auth.sent, ('guest@mail.com', 'Pass0123'));
    expect(login.state.status, SubmitStatus.success);
    expect(session.state.isAuthenticated, isTrue);
  });

  test('field errors from the server stay on the form', () async {
    auth.loginResult = const Err(Failure(FailureKind.validation, 'invalid', fields: {'email': 'unknown e-mail'}));

    await login.submit(email: 'a@b.com', password: 'x');

    expect(login.state.fieldError('email'), 'unknown e-mail');
    expect(session.state.isAuthenticated, isFalse);
  });

  test('starting offline does not sign the guest out', () async {
    auth.restored = Err(Failure.network());

    await session.start();

    expect(session.state.status, SessionStatus.unknown);
    expect(session.state.failure!.isOffline, isTrue);
  });

  test('an expired session clears the device only', () async {
    session.signedIn(guest);

    events.expired();
    await session.stream.first;

    expect(auth.localOnly, isTrue);
    expect(session.state.status, SessionStatus.guest);
    expect(session.state.message, isNotNull);
  });
}
