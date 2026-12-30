import 'package:flutter/material.dart';
import 'package:google_fonts/google_fonts.dart';

import 'app_colors.dart';
import 'app_overlay.dart';

abstract final class AppTheme {
  /// العناوين بخط تجوّل (نفس موقع الحجز) والنص بالمراعي
  static TextStyle display({double size = 16, FontWeight weight = FontWeight.w700, Color color = AppColors.text}) =>
      GoogleFonts.tajawal(fontSize: size, fontWeight: weight, color: color, height: 1.4);

  static ThemeData light() {
    final base = ThemeData(
      useMaterial3: true,
      brightness: Brightness.light,
      colorScheme: ColorScheme.fromSeed(
        seedColor: AppColors.primary,
        primary: AppColors.primary,
        onPrimary: AppColors.white,
        secondary: AppColors.brass,
        onSecondary: AppColors.white,
        surface: AppColors.canvas,
        onSurface: AppColors.text,
        error: AppColors.danger,
      ),
      scaffoldBackgroundColor: AppColors.canvas,
      splashFactory: InkRipple.splashFactory,
      // ألوان التموّج والتحويم من الهوية بدل الرمادي الافتراضي
      splashColor: AppColors.primary.withValues(alpha: .10),
      highlightColor: AppColors.primary.withValues(alpha: .05),
      hoverColor: AppColors.primary.withValues(alpha: .04),
    );

    final body = GoogleFonts.almaraiTextTheme(base.textTheme).apply(
      bodyColor: AppColors.text,
      displayColor: AppColors.text,
    );
    TextStyle? heading(TextStyle? style, FontWeight weight, {double height = 1.35}) => style == null
        ? null
        : GoogleFonts.tajawal(textStyle: style).copyWith(fontWeight: weight, height: height, color: AppColors.text);

    final text = body.copyWith(
      displayLarge: heading(body.displayLarge, FontWeight.w800, height: 1.2),
      displayMedium: heading(body.displayMedium, FontWeight.w800, height: 1.2),
      displaySmall: heading(body.displaySmall, FontWeight.w800, height: 1.25),
      headlineLarge: heading(body.headlineLarge, FontWeight.w800),
      headlineMedium: heading(body.headlineMedium, FontWeight.w800),
      headlineSmall: heading(body.headlineSmall, FontWeight.w800),
      titleLarge: heading(body.titleLarge, FontWeight.w800),
      titleMedium: heading(body.titleMedium, FontWeight.w700),
      titleSmall: heading(body.titleSmall, FontWeight.w700),
      bodyLarge: body.bodyLarge?.copyWith(height: 1.75, color: AppColors.body),
      bodyMedium: body.bodyMedium?.copyWith(height: 1.7, color: AppColors.body),
      bodySmall: body.bodySmall?.copyWith(height: 1.6, color: AppColors.muted),
      labelLarge: body.labelLarge?.copyWith(fontWeight: FontWeight.w700),
      labelMedium: body.labelMedium?.copyWith(fontWeight: FontWeight.w700, color: AppColors.body),
      labelSmall: body.labelSmall?.copyWith(fontWeight: FontWeight.w500, color: AppColors.muted, letterSpacing: 0),
    );

    final label = GoogleFonts.almarai(fontWeight: FontWeight.w700);

    return base.copyWith(
      textTheme: text,
      appBarTheme: AppBarTheme(
        backgroundColor: Colors.transparent,
        surfaceTintColor: Colors.transparent,
        elevation: 0,
        scrolledUnderElevation: 0,
        centerTitle: true,
        foregroundColor: AppColors.text,
        systemOverlayStyle: AppOverlay.dark,
        titleTextStyle: display(size: 17),
      ),
      inputDecorationTheme: InputDecorationTheme(
        filled: true,
        fillColor: AppColors.white,
        contentPadding: const EdgeInsets.symmetric(horizontal: 18, vertical: 17),
        hintStyle: label.copyWith(color: AppColors.muted, fontWeight: FontWeight.w400, fontSize: 14),
        labelStyle: label.copyWith(color: AppColors.muted, fontWeight: FontWeight.w400),
        floatingLabelStyle: label.copyWith(color: AppColors.primary),
        prefixIconColor: AppColors.muted,
        suffixIconColor: AppColors.muted,
        border: _border(Colors.transparent),
        enabledBorder: _border(AppColors.line),
        focusedBorder: _border(AppColors.primary, width: 1.6),
        errorBorder: _border(AppColors.danger),
        focusedErrorBorder: _border(AppColors.danger, width: 1.6),
      ),
      filledButtonTheme: FilledButtonThemeData(
        style: FilledButton.styleFrom(
          minimumSize: const Size.fromHeight(56),
          backgroundColor: AppColors.primary,
          foregroundColor: AppColors.white,
          textStyle: display(size: 16, color: AppColors.white),
          shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(AppDecor.radiusM)),
        ),
      ),
      outlinedButtonTheme: OutlinedButtonThemeData(
        style: OutlinedButton.styleFrom(
          minimumSize: const Size.fromHeight(52),
          foregroundColor: AppColors.primary,
          side: const BorderSide(color: AppColors.line, width: 1.4),
          textStyle: display(size: 15),
          shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(AppDecor.radiusM)),
        ),
      ),
      listTileTheme: ListTileThemeData(
        contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 2),
        titleTextStyle: label.copyWith(fontSize: 15, color: AppColors.text),
        subtitleTextStyle: label.copyWith(fontSize: 12.5, fontWeight: FontWeight.w400, color: AppColors.muted),
        iconColor: AppColors.primary,
      ),
      textButtonTheme: TextButtonThemeData(
        style: TextButton.styleFrom(foregroundColor: AppColors.primary, textStyle: label),
      ),
      chipTheme: ChipThemeData(
        backgroundColor: AppColors.white,
        selectedColor: AppColors.primary,
        side: const BorderSide(color: AppColors.line),
        labelStyle: label.copyWith(fontSize: 13, color: AppColors.text),
        secondaryLabelStyle: label.copyWith(fontSize: 13, color: AppColors.white),
        checkmarkColor: AppColors.white,
        shape: const StadiumBorder(),
        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
      ),
      snackBarTheme: SnackBarThemeData(
        behavior: SnackBarBehavior.floating,
        backgroundColor: AppColors.ink,
        contentTextStyle: label.copyWith(color: AppColors.white, fontWeight: FontWeight.w400, height: 1.5),
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(AppDecor.radiusM)),
        insetPadding: const EdgeInsets.fromLTRB(16, 0, 16, 110),
      ),
      bottomSheetTheme: const BottomSheetThemeData(
        backgroundColor: AppColors.canvas,
        surfaceTintColor: Colors.transparent,
        showDragHandle: true,
        dragHandleColor: AppColors.brass,
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.vertical(top: Radius.circular(AppDecor.radiusXL))),
      ),
      dialogTheme: DialogThemeData(
        backgroundColor: AppColors.white,
        surfaceTintColor: Colors.transparent,
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(AppDecor.radiusL)),
        titleTextStyle: display(size: 18),
        contentTextStyle: label.copyWith(fontSize: 14, height: 1.7, color: AppColors.body, fontWeight: FontWeight.w400),
      ),
      dividerTheme: const DividerThemeData(color: AppColors.line, thickness: 1, space: 1),
      progressIndicatorTheme: const ProgressIndicatorThemeData(color: AppColors.primary),
      switchTheme: SwitchThemeData(
        thumbColor: WidgetStateProperty.resolveWith((s) => s.contains(WidgetState.selected) ? AppColors.white : AppColors.muted),
        trackColor: WidgetStateProperty.resolveWith((s) => s.contains(WidgetState.selected) ? AppColors.primary : AppColors.mist),
        trackOutlineColor: const WidgetStatePropertyAll(Colors.transparent),
      ),
      pageTransitionsTheme: const PageTransitionsTheme(
        builders: {
          TargetPlatform.android: CupertinoPageTransitionsBuilder(),
          TargetPlatform.iOS: CupertinoPageTransitionsBuilder(),
        },
      ),
    );
  }

  static OutlineInputBorder _border(Color color, {double width = 1.2}) => OutlineInputBorder(
        borderRadius: BorderRadius.circular(AppDecor.radiusM),
        borderSide: BorderSide(color: color, width: width),
      );
}
