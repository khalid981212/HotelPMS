/**
 * يدير الـ Anti-Forgery Token الخاص بـ ASP.NET MVC
 * و JWT Token إن وُجد.
 */
export const tokenManager = {
    // يقرأ Anti-Forgery Token من الـ DOM
    getAntiForgeryToken() {
        const tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
        return tokenInput?.value || null;
    },

    // اللوحة تستعمل الكوكي (BFF): رمز الوصول لا يصل للمتصفح أبداً
    getAuthToken() {
        return null;
    },

    setAuthToken(token) {
        if (token) sessionStorage.setItem('authToken', token);
    },

    clearAuthToken() {
        sessionStorage.removeItem('authToken');
    }
};
