import '../../../../core/utils/json.dart';
import '../../domain/entities/user.dart';

abstract final class UserMapper {
  static User fromJson(Json json) => User(
        id: json.str('id'),
        email: json.str('email'),
        firstName: json.str('firstName'),
        lastName: json.strOrNull('lastName'),
        fullName: json.str('fullName'),
        phone: json.strOrNull('phone'),
        roles: json.strings('roles'),
      );

  static Json toJson(User user) => {
        'id': user.id,
        'email': user.email,
        'firstName': user.firstName,
        'lastName': user.lastName,
        'fullName': user.fullName,
        'phone': user.phone,
        'roles': user.roles,
      };
}
