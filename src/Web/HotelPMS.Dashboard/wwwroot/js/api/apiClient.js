import { API_CONFIG } from './config.js';
import { tokenManager } from './tokenManager.js';
import { errorHandler } from './errorHandler.js';
import { eventBus, EVENTS } from './eventBus.js';

const axios = globalThis.axios;

if (!axios) {
    throw new Error('Axios not loaded. Make sure the local axios script (~/lib/axios/axios.min.js) is included in _Layout.cshtml before this module.');
}

const apiClient = axios.create({
    baseURL: API_CONFIG.baseURL,
    timeout: API_CONFIG.timeout,
    withCredentials: API_CONFIG.withCredentials,
    headers: { ...API_CONFIG.headers }
});

const pendingRequests = new Map();

const getRequestKey = (config) =>
    `${config.method}:${config.url}:${JSON.stringify(config.params || {})}`;

const cache = new Map();
const DEFAULT_TTL = 60_000;

const getCacheKey = (config) =>
    `get:${config.url}:${JSON.stringify(config.params || {})}`;

// الخدمات تلف كل رد في { data, errors, message, statusCode }
// يُفك الغلاف هنا مرة واحدة، فتستقبل الصفحات البيانات مباشرة
function isEnvelope(body) {
    return !!body && typeof body === 'object' && 'statusCode' in body && ('data' in body || 'errors' in body || 'message' in body);
}

function unwrapSuccessEnvelope(body) {
    if (!isEnvelope(body)) return body;

    if (body.data !== null && body.data !== undefined) {
        // الرسالة تُضاف إلى البيانات إن كانت كائناً
        if (typeof body.data === 'object' && body.message && body.data.message === undefined) {
            body.data.message = body.message;
        }
        return body.data;
    }

    // عمليات بلا بيانات (حذف، استعادة): تبقى الرسالة فقط
    return { message: body.message };
}

function unwrapErrorEnvelope(body) {
    if (!isEnvelope(body)) return body;

    // عند الفشل السبب نص في errors، وأخطاء الحقول في data.fields لعرضها تحت كل حقل
    return { message: body.errors || body.message || null, fields: body.data?.fields || null };
}

// Request Interceptor
apiClient.interceptors.request.use(
    (config) => {
        const requestKey = getRequestKey(config);
        if (pendingRequests.has(requestKey)) {
            const oldController = pendingRequests.get(requestKey);
            oldController.abort();
        }
        const controller = new AbortController();
        config.signal = controller.signal;
        pendingRequests.set(requestKey, controller);
        config._requestKey = requestKey;

        const unsafeMethods = ['post', 'put', 'patch', 'delete'];
        if (unsafeMethods.includes(config.method?.toLowerCase())) {
            const antiForgery = tokenManager.getAntiForgeryToken();
            if (antiForgery) {
                config.headers['RequestVerificationToken'] = antiForgery;
            }
        }

        if (!config.skipAuth) {
            const authToken = tokenManager.getAuthToken();
            if (authToken) {
                config.headers['Authorization'] = `Bearer ${authToken}`;
            }
        }

        if (config.data instanceof FormData) {
            delete config.headers['Content-Type'];
        }

        return config;
    },
    (error) => Promise.reject(errorHandler.handle(error))
);

// Response Interceptor
apiClient.interceptors.response.use(
    (response) => {
        if (response.config._requestKey) {
            pendingRequests.delete(response.config._requestKey);
        }

        response.data = unwrapSuccessEnvelope(response.data);

        return response;
    },
    async (error) => {
        if (error.config?._requestKey) {
            pendingRequests.delete(error.config._requestKey);
        }

        if (axios.isCancel(error)) {
            return Promise.reject(new Error('CANCELLED'));
        }

        const config = error.config;
        const { retry } = API_CONFIG;

        if (
            retry?.enabled &&
            config &&
            error.response &&
            retry.retryableStatuses.includes(error.response.status) &&
            (retry.methods || ['get']).includes(config.method?.toLowerCase()) &&
            (config._retryCount || 0) < retry.maxAttempts
        ) {
            config._retryCount = (config._retryCount || 0) + 1;
            const delay = retry.delayMs * Math.pow(2, config._retryCount - 1);
            await new Promise((resolve) => setTimeout(resolve, delay));
            return apiClient(config);
        }

        if (error.response) {
            error.response.data = unwrapErrorEnvelope(error.response.data);
        }

        if (error.response?.status === 401 && !config?.skipAuth) {
            tokenManager.clearAuthToken();
            eventBus.emit(EVENTS.AUTH_UNAUTHORIZED, error);
        }

        const apiError = errorHandler.handle(error);

        if (error.response?.status >= 500) {
            eventBus.emit(EVENTS.SERVER_ERROR, apiError);
        }
        if (!error.response) {
            eventBus.emit(EVENTS.NETWORK_ERROR, apiError);
        }

        return Promise.reject(apiError);
    }
);

// GET wrapper with cache
const originalGet = apiClient.get.bind(apiClient);
apiClient.get = async function (url, config = {}) {
    const fakeConfig = { method: 'get', url, params: config.params };
    const key = getCacheKey(fakeConfig);

    if (config.cache === true) {
        const cached = cache.get(key);
        if (cached && Date.now() < cached.expiresAt) {
            return Promise.resolve(cached.value);
        }
    }

    const response = await originalGet(url, config);

    if (config.cache === true) {
        const ttl = config.cacheTtl || DEFAULT_TTL;
        cache.set(key, { value: response, expiresAt: Date.now() + ttl });
    }

    return response;
};

// Cache helpers
apiClient.invalidateCache = (pattern) => {
    if (!pattern) {
        cache.clear();
        return;
    }
    const regex = pattern instanceof RegExp ? pattern : new RegExp(pattern);
    for (const key of cache.keys()) {
        if (regex.test(key)) cache.delete(key);
    }
};

export default apiClient;
