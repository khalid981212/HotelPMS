import 'dart:async';

import 'package:equatable/equatable.dart';
import 'package:flutter_bloc/flutter_bloc.dart';

import '../../../../core/error/failure.dart';
import '../../../../core/error/result.dart';
import '../../../../core/session/session_events.dart';
import '../../domain/entities/user.dart';
import '../../domain/usecases/auth_usecases.dart';
import '../../../../core/i18n/app_text.dart';

part 'session_state.dart';

class SessionCubit extends Cubit<SessionState> {
  SessionCubit({
    required RestoreSessionUseCase restoreSession,
    required RefreshUserUseCase refreshUser,
    required LogoutUseCase logout,
    required SessionEvents events,
  })  : _restoreSession = restoreSession,
        _refreshUser = refreshUser,
        _logout = logout,
        super(const SessionState.unknown()) {
    _expiredSubscription = events.onExpired.listen((_) => _onExpired());
  }

  final RestoreSessionUseCase _restoreSession;
  final RefreshUserUseCase _refreshUser;
  final LogoutUseCase _logout;
  late final StreamSubscription<void> _expiredSubscription;

  Future<void> start() async {
    emit(const SessionState.unknown());
    final result = await _restoreSession();

    switch (result) {
      case Ok(value: final User user):
        emit(SessionState.authenticated(user));
        unawaited(refreshUser());
      case Ok():
        emit(const SessionState.guest());
      case Err(:final failure) when failure.kind == FailureKind.unauthorized:
        emit(const SessionState.guest());
      case Err(:final failure):
        emit(SessionState.unknown(failure: failure));
    }
  }

  void signedIn(User user) => emit(SessionState.authenticated(user));

  void userChanged(User user) {
    if (state.isAuthenticated) emit(SessionState.authenticated(user));
  }

  Future<void> refreshUser() async {
    final result = await _refreshUser();
    if (result case Ok(:final value)) userChanged(value);
  }

  Future<void> logout({bool allDevices = false}) async {
    await _logout(allDevices: allDevices);
    emit(SessionState.guest(message: 'سجّلت الخروج - رحلة سعيدة'.tr));
  }


  Future<void> _onExpired() async {
    if (!state.isAuthenticated) return;
    await _logout(localOnly: true);
    emit(SessionState.guest(message: 'انتهت جلستك - سجّل الدخول من جديد'.tr));
  }

  @override
  Future<void> close() async {
    await _expiredSubscription.cancel();
    return super.close();
  }
}
