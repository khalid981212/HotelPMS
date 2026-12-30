export const API_CONFIG = {
    baseURL: '/bff/api/v1', // الوسيط في اللوحة ← البوابة (رمز الدخول يُضاف في السيرفر)
    timeout: 15000, // 15 ثانية
    withCredentials: true, // مهم لإرسال الكوكيز مع الطلبات
    headers: {
        'Content-Type': 'application/json',
        'Accept': 'application/json',
        'X-Requested-With': 'XMLHttpRequest' // يساعد ASP.NET في تمييز طلبات AJAX
    },
    retry: {
        enabled: true,
        maxAttempts: 3,
        delayMs: 1000, // يتضاعف مع كل محاولة
        retryableStatuses: [408, 502, 503, 504],
        methods: ['get'] // لا نعيد العمليات المعدِّلة تلقائياً (دخول، دفع...) حتى لا تتكرر
    }
};
