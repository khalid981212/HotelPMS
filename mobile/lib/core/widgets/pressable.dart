import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter/physics.dart';
import 'package:flutter/services.dart';

import '../../app/theme/app_colors.dart';

class Pressable extends StatefulWidget {
  const Pressable({
    super.key,
    required this.child,
    this.onTap,
    this.scale = .96,
    this.haptic = true,
    this.radius,
    this.shadow = false,
    this.shadowColor = AppColors.primary,
    this.glowColor,
    this.margin,
  });

  final Widget child;
  final VoidCallback? onTap;
  final double scale;
  final bool haptic;

  /// زاوية البطاقة - تفعّل بقعة الضوء عند الضغط
  final double? radius;

  /// ظل متحرك يرتفع مع التحويم وينخفض مع الضغط (للبطاقات)
  final bool shadow;
  final Color shadowColor;

  final Color? glowColor;

  final EdgeInsetsGeometry? margin;

  @override
  State<Pressable> createState() => _PressableState();
}

class _PressableState extends State<Pressable> with TickerProviderStateMixin {
  static const _pressSpring = SpringDescription(mass: 1, stiffness: 520, damping: 20);
  static const _liftSpring = SpringDescription(mass: 1, stiffness: 300, damping: 24);

  /// الحجم: 1 طبيعي، أقل عند الضغط
  late final AnimationController _scale = AnimationController.unbounded(vsync: this, value: 1);

  /// الارتفاع: 0 على السطح، 1 مرتفع بالتحويم
  late final AnimationController _lift = AnimationController.unbounded(vsync: this);

  /// بقعة الضوء: تتسع بسرعة عند الضغط وتتلاشى ببطء بعد الرفع
  late final AnimationController _glow = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 260),
    reverseDuration: const Duration(milliseconds: 520),
  );

  Offset _touch = Offset.zero;
  bool _hovered = false;
  bool _pressed = false;

  bool get _enabled => widget.onTap != null;

  void _spring(AnimationController controller, SpringDescription spring, double target) {
    controller.animateWith(SpringSimulation(spring, controller.value, target, controller.velocity));
  }

  void _setPressed(bool value, [Offset? at]) {
    if (!_enabled) return;
    _pressed = value;
    if (at != null) _touch = at;
    _spring(_scale, _pressSpring, value ? widget.scale : (_hovered ? 1.015 : 1));
    _spring(_lift, _liftSpring, value ? -.4 : (_hovered ? 1 : 0));
    if (widget.radius != null) value ? _glow.forward(from: 0) : _glow.reverse();
  }

  void _setHovered(bool value) {
    if (!_enabled || _hovered == value) return;
    _hovered = value;
    if (_pressed) return;
    _spring(_scale, _pressSpring, value ? 1.015 : 1);
    _spring(_lift, _liftSpring, value ? 1 : 0);
  }

  @override
  void dispose() {
    _scale.dispose();
    _lift.dispose();
    _glow.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final radius = widget.radius;
    final borderRadius = radius == null ? null : BorderRadius.circular(radius);

    Widget content = widget.child;
    if (borderRadius != null) {
      final glow = widget.glowColor ?? AppColors.primary.withValues(alpha: .12);
      content = CustomPaint(
        foregroundPainter: _GlowPainter(animation: _glow, center: () => _touch, color: glow, radius: borderRadius),
        child: content,
      );
    }

    Widget result = MouseRegion(
      cursor: _enabled ? SystemMouseCursors.click : MouseCursor.defer,
      onEnter: (_) => _setHovered(true),
      onExit: (_) => _setHovered(false),
      child: GestureDetector(
        behavior: HitTestBehavior.opaque,
        onTapDown: _enabled ? (d) => _setPressed(true, d.localPosition) : null,
        onTapUp: _enabled ? (_) => _setPressed(false) : null,
        onTapCancel: _enabled ? () => _setPressed(false) : null,
        onTap: _enabled
            ? () {
                if (widget.haptic) HapticFeedback.selectionClick();
                widget.onTap!();
              }
            : null,
        child: AnimatedBuilder(
          animation: Listenable.merge([_scale, _lift]),
          builder: (context, child) {
            final lift = _lift.value;
            Widget body = child!;
            if (widget.shadow && borderRadius != null) {
              final elevation = lift.clamp(-.4, 1.2).toDouble();
              body = DecoratedBox(
                decoration: BoxDecoration(
                  borderRadius: borderRadius,
                  boxShadow: [
                    BoxShadow(
                      color: widget.shadowColor.withValues(alpha: (.10 + .10 * elevation).clamp(0.0, 1.0).toDouble()),
                      blurRadius: math.max(4, 18 + 18 * elevation),
                      spreadRadius: -6,
                      offset: Offset(0, math.max(2, 10 + 10 * elevation)),
                    ),
                  ],
                ),
                child: body,
              );
            }
            return Transform.translate(
              offset: Offset(0, -3 * lift.clamp(0.0, 1.0)),
              child: Transform.scale(scale: _scale.value, child: body),
            );
          },
          child: content,
        ),
      ),
    );

    if (widget.margin != null) result = Padding(padding: widget.margin!, child: result);
    return Semantics(button: _enabled, child: result);
  }
}

class _GlowPainter extends CustomPainter {
  _GlowPainter({required this.animation, required this.center, required this.color, required this.radius})
      : super(repaint: animation);

  final Animation<double> animation;
  final Offset Function() center;
  final Color color;
  final BorderRadius radius;

  @override
  void paint(Canvas canvas, Size size) {
    final t = animation.value;
    if (t == 0) return;

    final origin = center();
    final reach = Offset(math.max(origin.dx, size.width - origin.dx), math.max(origin.dy, size.height - origin.dy)).distance;
    final r = reach * Curves.easeOutCubic.transform(t);

    canvas
      ..save()
      ..clipRRect(radius.toRRect(Offset.zero & size));
    canvas.drawCircle(
      origin,
      r,
      Paint()
        ..shader = RadialGradient(
          colors: [color.withValues(alpha: color.a * t), color.withValues(alpha: 0)],
          stops: const [.35, 1],
        ).createShader(Rect.fromCircle(center: origin, radius: math.max(r, 1))),
    );
    canvas.restore();
  }

  @override
  bool shouldRepaint(_GlowPainter old) => old.color != color || old.radius != radius;
}
