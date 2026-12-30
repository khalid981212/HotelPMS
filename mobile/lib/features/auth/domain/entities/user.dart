import 'package:equatable/equatable.dart';

/// حساب الضيف (Customer) في خدمة الحسابات
class User extends Equatable {
  const User({
    required this.id,
    required this.email,
    required this.firstName,
    required this.fullName,
    this.lastName,
    this.phone,
    this.roles = const [],
  });

  final String id;
  final String email;
  final String firstName;
  final String? lastName;
  final String fullName;
  final String? phone;
  final List<String> roles;

  bool get isGuestAccount => roles.contains('Customer');

  String get initial {
    final name = fullName.trim();
    return name.isEmpty ? '؟' : String.fromCharCode(name.runes.first);
  }

  @override
  List<Object?> get props => [id, email, firstName, lastName, fullName, phone, roles];
}

/// بيانات التسجيل كما تطلبها خدمة الحسابات
class RegisterParams extends Equatable {
  const RegisterParams({
    required this.firstName,
    required this.lastName,
    required this.email,
    required this.phone,
    required this.password,
  });

  final String firstName;
  final String lastName;
  final String email;
  final String phone;
  final String password;

  @override
  List<Object?> get props => [firstName, lastName, email, phone];
}
