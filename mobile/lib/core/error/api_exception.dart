import 'failure.dart';

class ApiException implements Exception {
  const ApiException(this.kind, this.message, {this.statusCode, this.fields = const {}});

  final FailureKind kind;
  final String message;
  final int? statusCode;
  final Map<String, String> fields;

  Failure toFailure() => Failure(kind, message, fields: fields);

  @override
  String toString() => 'ApiException($statusCode, $kind): $message';
}
