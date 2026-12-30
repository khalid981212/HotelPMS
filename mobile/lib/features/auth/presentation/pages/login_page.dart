import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:go_router/go_router.dart';

import '../../../../app/router/routes.dart';
import '../../../../app/theme/app_colors.dart';
import '../../../../core/utils/submit_status.dart';
import '../../../../core/utils/validators.dart';
import '../../../../core/widgets/app_snack.dart';
import '../../../../core/widgets/app_text_field.dart';
import '../../../../core/widgets/primary_button.dart';
import '../../../../core/widgets/reveal.dart';
import '../cubit/auth_form_cubits.dart';
import '../widgets/auth_scaffold.dart';
import '../../../../core/i18n/app_text.dart';

class LoginPage extends StatefulWidget {
  const LoginPage({super.key});

  @override
  State<LoginPage> createState() => _LoginPageState();
}

class _LoginPageState extends State<LoginPage> {
  final _form = GlobalKey<FormState>();
  final _email = TextEditingController();
  final _password = TextEditingController();

  @override
  void dispose() {
    _email.dispose();
    _password.dispose();
    super.dispose();
  }

  void _submit() {
    FocusScope.of(context).unfocus();
    if (!(_form.currentState?.validate() ?? false)) return;
    context.read<LoginCubit>().submit(email: _email.text, password: _password.text);
  }

  @override
  Widget build(BuildContext context) {
    final from = GoRouterState.of(context).uri.queryParameters['from'];

    return BlocConsumer<LoginCubit, AuthFormState>(
      listenWhen: (a, b) =>
          a.status != b.status &&
          (b.status == SubmitStatus.success || (b.status == SubmitStatus.failure && b.failure!.fields.isEmpty)),
      listener: (context, state) {
        if (state.status == SubmitStatus.success) {
          leaveAuth(context, from);
        } else {
          AppSnack.error(context, state.failure!.message);
        }
      },
      builder: (context, state) {
        return AuthScaffold(
          title: 'أهلاً بعودتك'.tr,
          subtitle: 'سجّل الدخول لتجد كل حجوزاتك في مكان واحد'.tr,
          child: AutofillGroup(
            child: Form(
              key: _form,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  AppTextField(
                    controller: _email,
                    label: 'البريد الإلكتروني'.tr,
                    icon: Icons.alternate_email_rounded,
                    keyboardType: TextInputType.emailAddress,
                    autofillHints: const [AutofillHints.email],
                    textDirection: TextDirection.ltr,
                    validator: Validators.email,
                    serverError: state.fieldError('email'),
                  ).reveal(index: 1),
                  const SizedBox(height: 16),
                  PasswordField(
                    controller: _password,
                    validator: Validators.loginPassword,
                    serverError: state.fieldError('password'),
                    onSubmitted: (_) => _submit(),
                  ).reveal(index: 2),
                  Align(
                    alignment: AlignmentDirectional.centerEnd,
                    child: TextButton(
                      onPressed: () => context.push(Routes.forgotPassword),
                      child: Text('نسيت كلمة المرور؟'.tr),
                    ),
                  ).reveal(index: 3),
                  const SizedBox(height: 8),
                  PrimaryButton(
                    label: 'تسجيل الدخول'.tr,
                    icon: Icons.login_rounded,
                    isLoading: state.status.isBusy,
                    onPressed: _submit,
                  ).reveal(index: 4),
                  const SizedBox(height: 22),
                  Row(
                    mainAxisAlignment: MainAxisAlignment.center,
                    children: [
                      Text('ليس لديك حساب؟'.tr),
                      TextButton(
                        onPressed: () => context.pushReplacement(Routes.registerFrom(from)),
                        child: Text('أنشئ حساباً'.tr),
                      ),
                    ],
                  ).reveal(index: 5),
                  const SizedBox(height: 4),
                  TextButton.icon(
                    onPressed: () => context.go(Routes.home),
                    icon: const Icon(Icons.travel_explore_rounded, size: 18, color: AppColors.muted),
                    label: Text('احجز بلا حساب'.tr, style: const TextStyle(color: AppColors.muted)),
                  ).reveal(index: 6),
                ],
              ),
            ),
          ),
        );
      },
    );
  }
}
