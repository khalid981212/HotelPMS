import 'package:flutter/material.dart';
import 'package:flutter/physics.dart';

/// هوية نُزُل: أخضر عميق (حبر) · نحاسي · ورق عاجي - نفس موقع الحجز
abstract final class AppColors {
  // الأخضر العميق - اللون الأساسي
  static const ink = Color(0xFF0C2327);
  static const primaryDeep = Color(0xFF14343A);
  static const primary = Color(0xFF1F4B52);
  static const primaryBright = Color(0xFF2E6B72);
  static const primarySoft = Color(0xFFA9C4C2);
  static const primaryTint = Color(0xFFE3ECEA);

  // النحاسي - التمييز
  static const brass = Color(0xFFC29A52);
  static const brassDeep = Color(0xFF8E6A2C);
  static const brassSoft = Color(0xFFF3E8D2);

  // الطيني - التنبيه الدافئ (آخر غرف، غير قابل للاسترجاع)
  static const clay = Color(0xFFB5573A);
  static const clayDeep = Color(0xFF8F3F27);
  static const claySoft = Color(0xFFFBEDE6);

  static const canvas = Color(0xFFF6F0E4);
  static const mist = Color(0xFFEFE6D3);
  static const sand = Color(0xFFFBF7EF);
  static const white = Color(0xFFFFFDF8);

  static const text = Color(0xFF1E2A2C);
  static const body = Color(0xFF3A4A4B);
  static const muted = Color(0xFF6E7A78);
  static const line = Color(0xFFE2D7C1);

  // الحالات
  static const success = Color(0xFF2E7D5B);
  static const warning = Color(0xFFC08A2E);
  static const danger = Color(0xFFB4443A);
  static const info = Color(0xFF2E5C7A);
}

abstract final class AppDecor {
  static const radiusS = 12.0;
  static const radiusM = 16.0;
  static const radiusL = 24.0;
  static const radiusXL = 32.0;

  /// قوس النافذة: أعلى دائري وأسفل شبه مربع - رمز الهوية
  static const archRadius = BorderRadius.vertical(top: Radius.circular(999), bottom: Radius.circular(14));

  static const primaryGradient = LinearGradient(
    begin: Alignment.topRight,
    end: Alignment.bottomLeft,
    colors: [AppColors.primaryBright, AppColors.primary, AppColors.primaryDeep],
    stops: [0, .5, 1],
  );

  static const brassGradient = LinearGradient(
    begin: Alignment.topRight,
    end: Alignment.bottomLeft,
    colors: [Color(0xFFD9B979), AppColors.brass, AppColors.brassDeep],
  );

  static const clayGradient = LinearGradient(
    begin: Alignment.topRight,
    end: Alignment.bottomLeft,
    colors: [Color(0xFFD27E62), AppColors.clay, AppColors.clayDeep],
  );

  static const nightGradient = LinearGradient(
    begin: Alignment.topRight,
    end: Alignment.bottomLeft,
    colors: [AppColors.primary, AppColors.primaryDeep, AppColors.ink],
  );

  static List<BoxShadow> soft([Color color = AppColors.primaryDeep]) => [
        BoxShadow(color: color.withValues(alpha: .05), blurRadius: 2, offset: const Offset(0, 1)),
        BoxShadow(color: color.withValues(alpha: .07), blurRadius: 12, spreadRadius: -2, offset: const Offset(0, 6)),
        BoxShadow(color: color.withValues(alpha: .08), blurRadius: 36, spreadRadius: -8, offset: const Offset(0, 18)),
      ];

  static List<BoxShadow> glow(Color color) => [
        BoxShadow(color: color.withValues(alpha: .18), blurRadius: 6, offset: const Offset(0, 3)),
        BoxShadow(color: color.withValues(alpha: .30), blurRadius: 26, spreadRadius: -6, offset: const Offset(0, 14)),
      ];

  static BoxDecoration card({double radius = radiusL, Color color = AppColors.white}) => BoxDecoration(
        color: color,
        borderRadius: BorderRadius.circular(radius),
        border: Border.all(color: AppColors.line.withValues(alpha: .7)),
        boxShadow: soft(),
      );
}

abstract final class AppMotion {
  static const fast = Duration(milliseconds: 200);
  static const medium = Duration(milliseconds: 380);
  static const slow = Duration(milliseconds: 680);
  static const stagger = Duration(milliseconds: 55);

  /// خروج سريع وهبوط ناعم - للظهور والانزلاق
  static const ease = Cubic(.2, .9, .25, 1);

  static const spring = SpringCurve(stiffness: 260, damping: 24);

  /// نابض أكثر حيوية - للمؤشرات والأزرار المختارة
  static const bouncy = SpringCurve(stiffness: 300, damping: 16);

  static const navSpring = SpringDescription(mass: 1, stiffness: 340, damping: 26);
}

class SpringCurve extends Curve {
  const SpringCurve({required this.stiffness, required this.damping});

  final double stiffness;
  final double damping;

  @override
  double transformInternal(double t) {
    final simulation = SpringSimulation(SpringDescription(mass: 1, stiffness: stiffness, damping: damping), 0, 1, 0);
    return simulation.x(t * 9.2 / damping);
  }
}
