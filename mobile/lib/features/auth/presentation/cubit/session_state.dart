part of 'session_cubit.dart';

enum SessionStatus { unknown, authenticated, guest }

class SessionState extends Equatable {
  const SessionState._({required this.status, this.user, this.message, this.failure});

  const SessionState.unknown({Failure? failure}) : this._(status: SessionStatus.unknown, failure: failure);

  const SessionState.authenticated(User user) : this._(status: SessionStatus.authenticated, user: user);

  const SessionState.guest({String? message}) : this._(status: SessionStatus.guest, message: message);

  final SessionStatus status;
  final User? user;

  /// رسالة تُعرض مرة (انتهاء الجلسة، الخروج)
  final String? message;

  /// تعذّر استعادة الجلسة عند التشغيل
  final Failure? failure;

  bool get isAuthenticated => status == SessionStatus.authenticated;
  bool get isReady => status != SessionStatus.unknown;

  @override
  List<Object?> get props => [status, user, message, failure];
}
