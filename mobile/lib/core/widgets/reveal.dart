import 'package:flutter/widgets.dart';
import 'package:flutter_animate/flutter_animate.dart';

import '../../app/theme/app_colors.dart';

extension Reveal on Widget {
  Widget reveal({int index = 0, double dy = 22, Duration? delay}) => animate(delay: delay ?? _delay(index))
      .fadeIn(duration: AppMotion.fast, curve: Curves.easeOut)
      .moveY(begin: dy, end: 0, duration: AppMotion.slow, curve: AppMotion.spring);

  Widget popIn({int index = 0}) => animate(delay: _delay(index))
      .fadeIn(duration: AppMotion.fast)
      .scaleXY(begin: .7, end: 1, duration: AppMotion.slow, curve: AppMotion.bouncy);

  Widget slideIn({int index = 0}) => animate(delay: _delay(index))
      .fadeIn(duration: AppMotion.fast)
      .moveX(begin: -36, end: 0, duration: AppMotion.slow, curve: AppMotion.spring)
      .rotate(begin: -.008, end: 0, duration: AppMotion.slow, curve: AppMotion.spring);
}

Duration _delay(int index) {
  final i = index.clamp(0, 10);
  final ms = (55 * i - 2.5 * i * (i - 1)).round();
  return Duration(milliseconds: ms);
}
