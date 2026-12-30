import 'package:equatable/equatable.dart';
import 'package:flutter_bloc/flutter_bloc.dart';

import '../../../../core/error/failure.dart';
import '../../../../core/error/result.dart';
import '../../../../core/utils/submit_status.dart';
import '../../domain/entities/user.dart';
import '../../domain/usecases/auth_usecases.dart';
import 'session_cubit.dart';

class AuthFormState extends Equatable {
  const AuthFormState({this.status = SubmitStatus.idle, this.failure, this.message});

  final SubmitStatus status;
  final Failure? failure;
  final String? message;

  String? fieldError(String name) => failure?.fieldError(name);

  @override
  List<Object?> get props => [status, failure, message];
}

class LoginCubit extends Cubit<AuthFormState> {
  LoginCubit(this._login, this._session) : super(const AuthFormState());

  final LoginUseCase _login;
  final SessionCubit _session;

  Future<void> submit({required String email, required String password}) async {
    if (state.status.isBusy) return;
    emit(const AuthFormState(status: SubmitStatus.submitting));
    final result = await _login(email: email, password: password);
    if (isClosed) return;
    _finish(result);
  }

  void _finish(Result<User> result) {
    switch (result) {
      case Ok(:final value):
        emit(const AuthFormState(status: SubmitStatus.success));
        _session.signedIn(value);
      case Err(:final failure):
        emit(AuthFormState(status: SubmitStatus.failure, failure: failure));
    }
  }
}

class RegisterCubit extends Cubit<AuthFormState> {
  RegisterCubit(this._register, this._session) : super(const AuthFormState());

  final RegisterUseCase _register;
  final SessionCubit _session;

  Future<void> submit(RegisterParams params) async {
    if (state.status.isBusy) return;
    emit(const AuthFormState(status: SubmitStatus.submitting));
    final result = await _register(params);
    if (isClosed) return;
    switch (result) {
      case Ok(:final value):
        emit(const AuthFormState(status: SubmitStatus.success));
        _session.signedIn(value);
      case Err(:final failure):
        emit(AuthFormState(status: SubmitStatus.failure, failure: failure));
    }
  }
}

class ForgotPasswordState extends AuthFormState {
  const ForgotPasswordState({super.status, super.failure, super.message, this.codeSent = false, this.email = '', this.done = false});

  final bool codeSent;
  final String email;
  final bool done;

  @override
  List<Object?> get props => [...super.props, codeSent, email, done];
}

class ForgotPasswordCubit extends Cubit<ForgotPasswordState> {
  ForgotPasswordCubit({required RequestPasswordResetUseCase request, required ResetPasswordUseCase reset})
      : _request = request,
        _reset = reset,
        super(const ForgotPasswordState());

  final RequestPasswordResetUseCase _request;
  final ResetPasswordUseCase _reset;

  Future<void> sendCode(String email) async {
    if (state.status.isBusy) return;
    emit(ForgotPasswordState(status: SubmitStatus.submitting, codeSent: state.codeSent, email: email));
    final result = await _request(email);
    if (isClosed) return;
    switch (result) {
      case Ok(:final value):
        emit(ForgotPasswordState(codeSent: true, email: email, message: value));
      case Err(:final failure):
        emit(ForgotPasswordState(status: SubmitStatus.failure, failure: failure, codeSent: state.codeSent, email: email));
    }
  }

  Future<void> reset({required String code, required String newPassword}) async {
    if (state.status.isBusy) return;
    emit(ForgotPasswordState(status: SubmitStatus.submitting, codeSent: true, email: state.email));
    final result = await _reset(email: state.email, code: code, newPassword: newPassword);
    if (isClosed) return;
    switch (result) {
      case Ok(:final value):
        emit(ForgotPasswordState(status: SubmitStatus.success, codeSent: true, email: state.email, message: value, done: true));
      case Err(:final failure):
        emit(ForgotPasswordState(status: SubmitStatus.failure, failure: failure, codeSent: true, email: state.email));
    }
  }

  void changeEmail() => emit(const ForgotPasswordState());
}
