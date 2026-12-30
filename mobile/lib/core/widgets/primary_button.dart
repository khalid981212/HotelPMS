import 'package:flutter/material.dart';

import '../../app/theme/app_colors.dart';
import '../../app/theme/app_theme.dart';
import 'pressable.dart';

enum ButtonTone { primary, accent, light }

class PrimaryButton extends StatelessWidget {
  const PrimaryButton({
    super.key,
    required this.label,
    required this.onPressed,
    this.icon,
    this.isLoading = false,
    this.tone = ButtonTone.primary,
    this.height = 56,
    this.shine = false,
  });

  final String label;
  final VoidCallback? onPressed;
  final IconData? icon;
  final bool isLoading;
  final ButtonTone tone;
  final double height;

  final bool shine;

  @override
  Widget build(BuildContext context) {
    final enabled = onPressed != null && !isLoading;
    final (background, toneForeground) = switch (tone) {
      ButtonTone.primary => (AppColors.primary, AppColors.white),
      ButtonTone.accent => (AppColors.brass, AppColors.ink),
      ButtonTone.light => (AppColors.white, AppColors.primary),
    };
    final foreground = onPressed == null ? AppColors.muted : toneForeground;

    final content = Row(
      mainAxisAlignment: MainAxisAlignment.center,
      children: [
        if (icon != null) ...[Icon(icon, color: foreground, size: 20), const SizedBox(width: 10)],
        Flexible(
          child: Text(
            label,
            maxLines: 1,
            overflow: TextOverflow.ellipsis,
            style: AppTheme.display(size: 16, weight: FontWeight.w600, color: foreground),
          ),
        ),
      ],
    );

    return Semantics(
      button: true,
      enabled: enabled,
      label: label,
      child: Pressable(
        onTap: enabled ? onPressed : null,
        scale: .96,
        radius: AppDecor.radiusM,
        glowColor: tone == ButtonTone.light ? null : AppColors.white.withValues(alpha: .28),
        child: AnimatedContainer(
          duration: AppMotion.fast,
          height: height,
          padding: const EdgeInsets.symmetric(horizontal: 20),
          alignment: Alignment.center,
          decoration: BoxDecoration(
            color: onPressed == null ? AppColors.mist : background,
            borderRadius: BorderRadius.circular(AppDecor.radiusM),
            border: tone == ButtonTone.light ? Border.all(color: AppColors.line) : null,
            boxShadow: enabled && tone != ButtonTone.light ? AppDecor.glow(background) : null,
          ),
          child: AnimatedSwitcher(
            duration: AppMotion.fast,
            transitionBuilder: (child, animation) => FadeTransition(
              opacity: animation,
              child: ScaleTransition(scale: Tween(begin: .8, end: 1.0).animate(animation), child: child),
            ),
            child: isLoading
                ? SizedBox(
                    key: const ValueKey('loading'),
                    width: 22,
                    height: 22,
                    child: CircularProgressIndicator(strokeWidth: 2.4, color: foreground),
                  )
                : KeyedSubtree(key: const ValueKey('label'), child: content),
          ),
        ),
      ),
    );
  }
}
