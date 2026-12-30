import 'package:equatable/equatable.dart';
import '../i18n/app_text.dart';

enum FailureKind {
  network,
  timeout,
  unauthorized,
  forbidden,
  notFound,
  validation,
  tooManyRequests,
  server,
  unknown,
}

class Failure extends Equatable {
  const Failure(this.kind, this.message, {this.fields = const {}});

  Failure.network() : this(FailureKind.network, 'تحقق من اتصالك بالإنترنت ثم حاول مرة أخرى'.tr);

  Failure.unknown() : this(FailureKind.unknown, 'حدث خطأ غير متوقع - حاول مرة أخرى'.tr);

  final FailureKind kind;
  final String message;

  final Map<String, String> fields;

  String? fieldError(String name) => fields[name];

  bool get isOffline => kind == FailureKind.network || kind == FailureKind.timeout;

  @override
  List<Object?> get props => [kind, message, fields];
}
