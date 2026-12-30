import 'dart:developer' as developer;

import 'api_exception.dart';
import 'failure.dart';

sealed class Result<T> {
  const Result();

  bool get isOk => this is Ok<T>;

  T? get valueOrNull => switch (this) {
        Ok<T>(:final value) => value,
        Err<T>() => null,
      };

  Failure? get failureOrNull => switch (this) {
        Ok<T>() => null,
        Err<T>(:final failure) => failure,
      };
}

final class Ok<T> extends Result<T> {
  const Ok(this.value);
  final T value;
}

final class Err<T> extends Result<T> {
  const Err(this.failure);
  final Failure failure;
}

Future<Result<T>> guard<T>(Future<T> Function() action) async {
  try {
    return Ok(await action());
  } on ApiException catch (e) {
    return Err(e.toFailure());
  } on Exception catch (e, stack) {
    developer.log('guard', error: e, stackTrace: stack);
    return Err(Failure.unknown());
  }
}
