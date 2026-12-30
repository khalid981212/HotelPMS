export class ApiError extends Error {
    constructor(message, status, data, originalError) {
        super(message);
        this.name = 'ApiError';
        this.status = status;
        this.data = data;
        this.originalError = originalError;
    }

    /** هل هذا خطأ Validation من ASP.NET ModelState؟ */
    isValidation() {
        if (this.status !== 400 && this.status !== 422) return false;
        return !!(this.data && (this.data.fields || this.data.ModelState));
    }

    /** دالة مساعدة لقراءة قاموس الأخطاء بشكل موحّد */
    get errors() {
        if (!this.data) return {};
        return this.data.fields || this.data.errors || this.data.ModelState || {};
    }

    /** للسجلّات */
    toJSON() {
        return {
            name: this.name,
            message: this.message,
            status: this.status,
            data: this.data
        };
    }
}

export const errorHandler = {
    /**
     * يحوّل أخطاء Axios إلى ApiError برسائل مفهومة.
     */
    handle(error) {
        // إذا كان أصلاً ApiError (مثلاً من interceptor آخر) - مرّره كما هو
        if (error instanceof ApiError) return error;

        // الخادم رد بكود خطأ
        if (error?.response) {
            const { status, data } = error.response;
            const message = this._getMessageByStatus(status, data);
            return new ApiError(message, status, data, error);
        }

        // الطلب أُرسل لكن لم يصل رد (شبكة/timeout)
        if (error?.request) {
            const isTimeout = error.code === 'ECONNABORTED';
            const message = isTimeout
                ? 'انتهت مهلة الاتصال بالخادم'
                : 'تعذّر الاتصال بالخادم، تحقق من الإنترنت';
            return new ApiError(message, 0, null, error);
        }

        // خطأ في إعداد الطلب نفسه
        return new ApiError(error?.message || 'حدث خطأ غير متوقع', -1, null, error);
    },

    _getMessageByStatus(status, data) {
        // إذا الخادم أرسل رسالة مخصصة، استخدمها
        if (data?.message) return data.message;
        if (data?.error) return data.error;
        if (data?.title) return data.title; // ProblemDetails
        if (typeof data === 'string') return data;

        const messages = {
            400: 'طلب غير صحيح، تحقق من البيانات المرسلة',
            401: 'يجب تسجيل الدخول للمتابعة',
            403: 'ليس لديك صلاحية لتنفيذ هذا الإجراء',
            404: 'العنصر المطلوب غير موجود',
            409: 'تعارض في البيانات (قد يكون العنصر موجوداً مسبقاً)',
            422: 'البيانات المدخلة غير صالحة',
            429: 'عدد الطلبات كثير جداً، حاول لاحقاً',
            500: 'خطأ في الخادم، حاول لاحقاً',
            502: 'الخادم غير متاح حالياً',
            503: 'الخدمة غير متوفرة مؤقتاً'
        };

        return messages[status] || `حدث خطأ (${status})`;
    }
};
