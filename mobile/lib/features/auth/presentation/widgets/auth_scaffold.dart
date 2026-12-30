import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_animate/flutter_animate.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:go_router/go_router.dart';

import '../../../../app/router/routes.dart';
import '../../../../app/theme/app_colors.dart';
import '../../../../core/widgets/aurora_background.dart';
import '../../../../core/widgets/brand_mark.dart';
import '../cubit/session_cubit.dart';
import '../../../../app/theme/app_overlay.dart';
import '../../../../core/i18n/app_text.dart';

class AuthScaffold extends StatelessWidget {
  const AuthScaffold({super.key, required this.title, required this.subtitle, required this.child, this.showBack = true});

  final String title;
  final String subtitle;
  final Widget child;
  final bool showBack;

  void _leave(BuildContext context) {
    final from = Routes.safeReturn(GoRouterState.of(context).uri.queryParameters['from']);
    if (from != null) {
      context.go(from);
    } else if (context.canPop()) {
      context.pop();
    } else {
      context.go(Routes.home);
    }
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final top = MediaQuery.paddingOf(context).top;

    final header = Padding(
      padding: EdgeInsets.fromLTRB(20, top + 8, 20, 30),
      child: Column(
        children: [
          Align(
            alignment: AlignmentDirectional.centerStart,
            child: showBack && Navigator.of(context).canPop()
                ? IconButton(
                    onPressed: () => Navigator.of(context).maybePop(),
                    icon: const Icon(Icons.arrow_back_rounded, color: AppColors.white),
                    tooltip: 'رجوع'.tr,
                  )
                : const SizedBox(height: 48),
          ),
          const BrandMark(size: 58, ring: true)
              .animate()
              .fadeIn(duration: 500.ms)
              .scaleXY(begin: .7, end: 1, duration: 900.ms, curve: AppMotion.bouncy),
          const SizedBox(height: 18),
          Text(title, style: theme.textTheme.headlineSmall?.copyWith(color: AppColors.white))
              .animate()
              .fadeIn(delay: 150.ms)
              .moveY(begin: 16, end: 0, delay: 150.ms, duration: 800.ms, curve: AppMotion.spring),
          const SizedBox(height: 6),
          Text(
            subtitle,
            textAlign: TextAlign.center,
            style: theme.textTheme.bodyMedium?.copyWith(color: AppColors.white.withValues(alpha: .88)),
          ).animate().fadeIn(delay: 250.ms),
        ],
      ),
    );

    final sheet = Container(
      decoration: const BoxDecoration(
        color: AppColors.canvas,
        borderRadius: BorderRadius.vertical(top: Radius.circular(AppDecor.radiusXL)),
      ),
      padding: EdgeInsets.fromLTRB(22, 30, 22, 24 + MediaQuery.paddingOf(context).bottom),
      child: child,
    ).animate().fadeIn(duration: 300.ms).moveY(begin: 80, end: 0, duration: 900.ms, curve: AppMotion.spring);

    return BlocListener<SessionCubit, SessionState>(
      listenWhen: (previous, current) => !previous.isAuthenticated && current.isAuthenticated,
      listener: (context, _) => _leave(context),
      child: AnnotatedRegion<SystemUiOverlayStyle>(
        value: AppOverlay.light,
        child: Scaffold(
          backgroundColor: AppColors.primaryDeep,
          body: AuroraBackground(
            child: CustomScrollView(
              slivers: [
                SliverToBoxAdapter(child: header),
                SliverFillRemaining(hasScrollBody: false, child: sheet),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

void leaveAuth(BuildContext context, String? from) {
  // نأخذ الراوتر الآن: تسجيل الدخول يحدّث المسارات وقد تُبنى هذه الصفحة من جديد قبل الإطار التالي
  final router = GoRouter.of(context);
  WidgetsBinding.instance.addPostFrameCallback((_) {
    String current() => router.routerDelegate.currentConfiguration.uri.path;

    // الـ redirect نقلنا فعلاً
    if (!Routes.guestOnly.contains(current())) return;

    final target = Routes.safeReturn(from);
    if (target != null) {
      router.go(target);
      return;
    }
    while (Routes.guestOnly.contains(current()) && router.canPop()) {
      router.pop();
    }
    if (Routes.guestOnly.contains(current())) router.go(Routes.home);
  });
}
