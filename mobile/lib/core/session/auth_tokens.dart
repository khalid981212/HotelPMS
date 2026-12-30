import 'package:equatable/equatable.dart';

/// زوج رموز الدخول كما يرجعه الخادم عند الدخول والتجديد
class AuthTokens extends Equatable {
  const AuthTokens({
    required this.accessToken,
    required this.accessTokenExpiresAt,
    required this.refreshToken,
    required this.refreshTokenExpiresAt,
  });

  factory AuthTokens.fromJson(Map<String, dynamic> json) => AuthTokens(
        accessToken: json['accessToken'] as String,
        accessTokenExpiresAt: DateTime.parse(json['accessTokenExpiresAt'] as String),
        refreshToken: json['refreshToken'] as String,
        refreshTokenExpiresAt: DateTime.parse(json['refreshTokenExpiresAt'] as String),
      );

  final String accessToken;
  final DateTime accessTokenExpiresAt;
  final String refreshToken;
  final DateTime refreshTokenExpiresAt;

  bool get isRefreshExpired => DateTime.now().toUtc().isAfter(refreshTokenExpiresAt.toUtc());

  Map<String, dynamic> toJson() => {
        'accessToken': accessToken,
        'accessTokenExpiresAt': accessTokenExpiresAt.toUtc().toIso8601String(),
        'refreshToken': refreshToken,
        'refreshTokenExpiresAt': refreshTokenExpiresAt.toUtc().toIso8601String(),
      };

  @override
  List<Object?> get props => [accessToken, refreshToken];
}
