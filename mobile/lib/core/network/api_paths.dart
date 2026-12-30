/// مسارات البوابة - لا تُكتب نصاً في المستودعات
abstract final class ApiPaths {
  // الحسابات
  static const login = '/api/v1/auth/login';
  static const register = '/api/v1/auth/register';
  static const refresh = '/api/v1/auth/refresh';
  static const logout = '/api/v1/auth/logout';
  static const me = '/api/v1/auth/me';
  static const changePassword = '/api/v1/auth/change-password';
  static const forgotPassword = '/api/v1/auth/forgot-password';
  static const resetPassword = '/api/v1/auth/reset-password';

  // أجهزة الإشعارات (Firebase)
  static const devices = '/api/v1/notifications/devices';
  static const removeDevice = '/api/v1/notifications/devices/remove';
}
