import apiClient from './apiClient.js';

export const createService = (resource) => {
    const baseUrl = `/${resource}`;
    // Pattern لمسح أي cache يتعلق بهذا الـ resource
    const invalidationPattern = new RegExp(`get:${baseUrl}`);

    const invalidate = () => apiClient.invalidateCache(invalidationPattern);

    return {
        async getAll(params = {}) {
            const { data } = await apiClient.get(baseUrl, { params });
            return data;
        },

        async getById(id) {
            if (!id) throw new Error('id is required');
            const { data } = await apiClient.get(`${baseUrl}/${id}`);
            return data;
        },

        async create(payload) {
            const { data } = await apiClient.post(baseUrl, payload);
            invalidate(); // مسح cache بعد الإضافة
            return data;
        },

        async update(id, payload) {
            if (!id) throw new Error('id is required');
            const { data } = await apiClient.put(`${baseUrl}/${id}`, payload);
            invalidate(); // مسح cache بعد التعديل
            return data;
        },

        async patch(id, payload) {
            if (!id) throw new Error('id is required');
            const { data } = await apiClient.patch(`${baseUrl}/${id}`, payload);
            invalidate();
            return data;
        },

        async remove(id) {
            if (!id) throw new Error('id is required');
            const { data } = await apiClient.delete(`${baseUrl}/${id}`);
            invalidate(); // مسح cache بعد الحذف
            return data;
        },

        async upload(id, file, fieldName = 'file', onProgress) {
            const formData = new FormData();
            formData.append(fieldName, file);
            const { data } = await apiClient.post(`${baseUrl}/${id}/upload`, formData, {
                onUploadProgress: (e) => {
                    if (onProgress && e.total) {
                        onProgress(Math.round((e.loaded * 100) / e.total));
                    }
                },
            });
            invalidate();
            return data;
        },

        async custom(method, endpoint, payload, config = {}) {
            const { data } = await apiClient.request({
                method,
                url: `${baseUrl}/${endpoint}`,
                data: payload,
                ...config,
            });
            // إبطال cache فقط للعمليات المعدِّلة
            if (['post', 'put', 'patch', 'delete'].includes(method.toLowerCase())) {
                invalidate();
            }
            return data;
        },

        /** مسح يدوي عند الحاجة */
        invalidateCache: invalidate,
    };
};
