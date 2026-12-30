import 'package:flutter/material.dart';

import '../../app/theme/app_colors.dart';

/// شعار نُزُل: قوس باب مفتوح بداخله مفتاح رأسه شعلة سراج - نفس رمز الموقع ولوحة التحكم
class BrandMark extends StatelessWidget {
  const BrandMark({super.key, this.size = 56, this.onDark = false, this.ring = false});

  final double size;
  final bool onDark;

  /// دائرة خلفية (شاشات الدخول والبداية)
  final bool ring;

  @override
  Widget build(BuildContext context) {
    final mark = CustomPaint(size: Size.square(size), painter: _MarkPainter(onDark: onDark || ring));
    if (!ring) return mark;
    return Container(
      width: size * 1.6,
      height: size * 1.6,
      alignment: Alignment.center,
      decoration: BoxDecoration(
        shape: BoxShape.circle,
        color: AppColors.white.withValues(alpha: .08),
        border: Border.all(color: AppColors.brass.withValues(alpha: .45), width: 1.4),
      ),
      child: mark,
    );
  }
}

/// المسارات على شبكة 64×64 مطابقة لملف nuzul-symbol.svg
class _MarkPainter extends CustomPainter {
  const _MarkPainter({required this.onDark});

  final bool onDark;

  @override
  void paint(Canvas canvas, Size size) {
    canvas.scale(size.width / 64);

    final arch = Path()
      ..moveTo(12, 58)
      ..lineTo(12, 30)
      ..cubicTo(12, 22, 17, 17.2, 24, 13.4)
      ..cubicTo(28, 11.2, 30.6, 8.8, 32, 6)
      ..cubicTo(33.4, 8.8, 36, 11.2, 40, 13.4)
      ..cubicTo(47, 17.2, 52, 22, 52, 30)
      ..lineTo(52, 58);
    canvas.drawPath(
      arch,
      Paint()
        ..color = onDark ? AppColors.sand : AppColors.primaryDeep
        ..style = PaintingStyle.stroke
        ..strokeWidth = 4.6
        ..strokeCap = StrokeCap.round
        ..strokeJoin = StrokeJoin.miter
        ..strokeMiterLimit = 10,
    );

    final core = Path()
      ..moveTo(32.9, 28.2)
      ..cubicTo(33.4, 30, 35, 31.4, 35, 33.8)
      ..arcToPoint(const Offset(29, 33.8), radius: const Radius.circular(3))
      ..cubicTo(29, 31.6, 31.2, 30.4, 32.9, 28.2)
      ..close();
    canvas.drawPath(core, Paint()..color = AppColors.brass);

    final flameAndKey = Path()
      ..moveTo(34.6, 18)
      ..cubicTo(35.4, 22.6, 39.2, 26.4, 39.2, 33.6)
      ..arcToPoint(const Offset(24.8, 33.6), radius: const Radius.circular(7.2))
      ..cubicTo(24.8, 27, 30.4, 24, 34.6, 18)
      ..close()
      ..moveTo(32, 40.8)
      ..lineTo(32, 55.5)
      ..moveTo(32, 49.5)
      ..lineTo(27.2, 49.5);
    canvas.drawPath(
      flameAndKey,
      Paint()
        ..color = AppColors.brass
        ..style = PaintingStyle.stroke
        ..strokeWidth = 4.1
        ..strokeCap = StrokeCap.round
        ..strokeJoin = StrokeJoin.round,
    );
  }

  @override
  bool shouldRepaint(_MarkPainter old) => old.onDark != onDark;
}
