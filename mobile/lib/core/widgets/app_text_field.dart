import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

import '../../app/theme/app_colors.dart';
import '../i18n/app_text.dart';

class AppTextField extends StatelessWidget {
  const AppTextField({
    super.key,
    required this.controller,
    required this.label,
    this.icon,
    this.hint,
    this.validator,
    this.serverError,
    this.keyboardType,
    this.textInputAction = TextInputAction.next,
    this.autofillHints,
    this.maxLines = 1,
    this.maxLength,
    this.onSubmitted,
    this.onChanged,
    this.enabled = true,
    this.textDirection,
    this.inputFormatters,
  });

  final TextEditingController controller;
  final String label;
  final IconData? icon;
  final String? hint;
  final String? Function(String?)? validator;
  final String? serverError;
  final TextInputType? keyboardType;
  final TextInputAction textInputAction;
  final Iterable<String>? autofillHints;
  final int maxLines;
  final int? maxLength;
  final ValueChanged<String>? onSubmitted;
  final ValueChanged<String>? onChanged;
  final bool enabled;
  final TextDirection? textDirection;
  final List<TextInputFormatter>? inputFormatters;

  @override
  Widget build(BuildContext context) {
    return TextFormField(
      controller: controller,
      enabled: enabled,
      validator: validator,
      keyboardType: keyboardType,
      textInputAction: textInputAction,
      autofillHints: autofillHints,
      maxLines: maxLines,
      maxLength: maxLength,
      onFieldSubmitted: onSubmitted,
      onChanged: onChanged,
      textDirection: textDirection,
      inputFormatters: inputFormatters,
      autovalidateMode: AutovalidateMode.onUnfocus,
      decoration: InputDecoration(
        labelText: label,
        hintText: hint,
        errorText: serverError,
        errorMaxLines: 3,
        counterText: '',
        prefixIcon: icon == null ? null : Icon(icon, color: AppColors.muted, size: 21),
      ),
    );
  }
}

/// كلمة مرور بزر إظهار/إخفاء
class PasswordField extends StatefulWidget {
  const PasswordField({
    super.key,
    required this.controller,
    this.label = 'كلمة المرور',
    this.validator,
    this.serverError,
    this.textInputAction = TextInputAction.done,
    this.onSubmitted,
    this.autofillHints = const [AutofillHints.password],
  });

  final TextEditingController controller;
  final String label;
  final String? Function(String?)? validator;
  final String? serverError;
  final TextInputAction textInputAction;
  final ValueChanged<String>? onSubmitted;
  final Iterable<String> autofillHints;

  @override
  State<PasswordField> createState() => _PasswordFieldState();
}

class _PasswordFieldState extends State<PasswordField> {
  bool _hidden = true;

  @override
  Widget build(BuildContext context) {
    return TextFormField(
      controller: widget.controller,
      obscureText: _hidden,
      validator: widget.validator,
      textInputAction: widget.textInputAction,
      onFieldSubmitted: widget.onSubmitted,
      autofillHints: widget.autofillHints,
      autovalidateMode: AutovalidateMode.onUnfocus,
      enableSuggestions: false,
      autocorrect: false,
      textDirection: TextDirection.ltr,
      decoration: InputDecoration(
        labelText: widget.label.tr,
        errorText: widget.serverError,
        errorMaxLines: 3,
        prefixIcon: const Icon(Icons.lock_outline_rounded, color: AppColors.muted, size: 21),
        suffixIcon: IconButton(
          tooltip: _hidden ? 'إظهار'.tr : 'إخفاء'.tr,
          icon: AnimatedSwitcher(
            duration: AppMotion.fast,
            child: Icon(
              _hidden ? Icons.visibility_outlined : Icons.visibility_off_outlined,
              key: ValueKey(_hidden),
              color: AppColors.muted,
            ),
          ),
          onPressed: () => setState(() => _hidden = !_hidden),
        ),
      ),
    );
  }
}
