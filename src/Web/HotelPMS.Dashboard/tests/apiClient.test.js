import test, { beforeEach } from 'node:test';
import assert from 'node:assert/strict';
import axios from 'axios';

// ما يوفره المتصفح: axios من _Layout ورمز Anti-Forgery من الصفحة
globalThis.axios = axios;
globalThis.document = { querySelector: () => ({ value: 'csrf-token' }) };
globalThis.sessionStorage = { getItem: () => null, setItem() {}, removeItem() {} };

const { default: apiClient } = await import('../wwwroot/js/api/apiClient.js');
const { createService } = await import('../wwwroot/js/api/createService.js');
const { API_CONFIG } = await import('../wwwroot/js/api/config.js');
API_CONFIG.retry.delayMs = 1;

let calls;
function server(reply) {
    calls = [];
    apiClient.defaults.adapter = async (config) => {
        calls.push(config);
        const { status = 200, body } = await reply(config, calls.length);
        const response = { status, data: body, headers: {}, config, request: {} };
        if (status < 400) return response;
        throw new axios.AxiosError('failed', undefined, config, {}, response);
    };
}

beforeEach(() => apiClient.invalidateCache());

test('unwraps the response envelope', async () => {
    server(() => ({ body: { statusCode: '200', data: { id: 7 }, message: 'تم' } }));
    const { data } = await apiClient.get('/rooms/7');
    assert.deepEqual(data, { id: 7, message: 'تم' });
});

test('retries a read when the service is unavailable', async () => {
    server((_, n) => (n < 3 ? { status: 503 } : { body: { statusCode: '200', data: [1] } }));
    const { data } = await apiClient.get('/rooms');
    assert.deepEqual(data, [1]);
    assert.equal(calls.length, 3);
});

test('never repeats a write automatically', async () => {
    server(() => ({ status: 503 }));
    await assert.rejects(apiClient.post('/payments', { amount: 10 }));
    assert.equal(calls.length, 1);
});

test('sends the anti-forgery token with writes only', async () => {
    server(() => ({ body: { statusCode: '200', data: {} } }));
    await apiClient.get('/rooms');
    await apiClient.post('/rooms', {});
    assert.equal(calls[0].headers.RequestVerificationToken, undefined);
    assert.equal(calls[1].headers.RequestVerificationToken, 'csrf-token');
});

test('exposes field errors from the service', async () => {
    server(() => ({ status: 400, body: { statusCode: '400', errors: 'البيانات غير صحيحة', data: { fields: { name: 'الاسم مطلوب' } } } }));
    await assert.rejects(apiClient.post('/rooms', {}), (error) => {
        assert.equal(error.message, 'البيانات غير صحيحة');
        assert.equal(error.isValidation(), true);
        assert.equal(error.errors.name, 'الاسم مطلوب');
        return true;
    });
});

test('a change clears the cached reads of the same resource', async () => {
    server(() => ({ body: { statusCode: '200', data: [] } }));
    const rooms = createService('rooms');
    await apiClient.get('/rooms', { cache: true });
    await apiClient.get('/rooms', { cache: true });
    assert.equal(calls.length, 1);

    await rooms.create({ name: '101' });
    await apiClient.get('/rooms', { cache: true });
    assert.equal(calls.length, 3);
});
