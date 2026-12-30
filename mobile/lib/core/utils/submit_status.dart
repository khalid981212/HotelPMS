/// حالة نموذج يُرسَل للخادم - مشتركة بين كل شاشات الإدخال
enum SubmitStatus {
  idle,
  submitting,
  success,
  failure;

  bool get isBusy => this == SubmitStatus.submitting;
}
