import 'dart:math' as math;

import 'package:flutter/material.dart';

import '../../app/theme/app_colors.dart';

class AuroraBackground extends StatefulWidget {
  const AuroraBackground({super.key, this.child, this.dark = true, this.intensity = 1});

  final Widget? child;
  final bool dark;
  final double intensity;

  @override
  State<AuroraBackground> createState() => _AuroraBackgroundState();
}

class _AuroraBackgroundState extends State<AuroraBackground> with SingleTickerProviderStateMixin {
  late final AnimationController _controller =
      AnimationController(vsync: this, duration: const Duration(seconds: 24))..repeat();

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return RepaintBoundary(
      child: CustomPaint(
        painter: _RipplePainter(_controller, dark: widget.dark, intensity: widget.intensity),
        child: widget.child,
      ),
    );
  }
}

class _RipplePainter extends CustomPainter {
  _RipplePainter(this.animation, {required this.dark, required this.intensity}) : super(repaint: animation);

  final Animation<double> animation;
  final bool dark;
  final double intensity;

  @override
  void paint(Canvas canvas, Size size) {
    final rect = Offset.zero & size;
    canvas.drawRect(
      rect,
      Paint()
        ..shader = (dark
                ? const LinearGradient(
                    begin: Alignment.topRight,
                    end: Alignment.bottomLeft,
                    colors: [AppColors.primary, AppColors.primaryDeep],
                  )
                : const LinearGradient(
                    begin: Alignment.topCenter,
                    end: Alignment.bottomCenter,
                    colors: [AppColors.primaryTint, AppColors.canvas],
                  ))
            .createShader(rect),
    );

    final t = animation.value * 2 * math.pi;
    final stroke = dark ? AppColors.white : AppColors.primary;

    // حلقات متداخلة: مركزان يتحركان على مسارين بطيئين
    final centers = [
      Offset(size.width * (.92 + .04 * math.sin(t)), size.height * (.08 + .05 * math.cos(t))),
      Offset(size.width * (.05 + .05 * math.cos(t * .7)), size.height * (.95 + .04 * math.sin(t * .7))),
    ];
    for (final (i, center) in centers.indexed) {
      for (var ring = 1; ring <= 4; ring++) {
        final radius = size.shortestSide * (.22 * ring + .03 * math.sin(t + ring + i));
        canvas.drawCircle(
          center,
          radius,
          Paint()
            ..style = PaintingStyle.stroke
            ..strokeWidth = 1.2
            ..color = stroke.withValues(alpha: (dark ? .09 : .07) * intensity * (1 - ring * .18)),
        );
      }
    }

    // وهج مرجاني خافت واحد يعطي دفئاً للزاوية
    final glowCenter = Offset(size.width * (.15 + .05 * math.sin(t * .5)), size.height * .2);
    final glowRadius = size.longestSide * .45;
    canvas.drawCircle(
      glowCenter,
      glowRadius,
      Paint()
        ..shader = RadialGradient(
          colors: [AppColors.clay.withValues(alpha: (dark ? .16 : .1) * intensity), AppColors.clay.withValues(alpha: 0)],
        ).createShader(Rect.fromCircle(center: glowCenter, radius: glowRadius)),
    );
  }

  @override
  bool shouldRepaint(_RipplePainter old) => old.dark != dark || old.intensity != intensity;
}
