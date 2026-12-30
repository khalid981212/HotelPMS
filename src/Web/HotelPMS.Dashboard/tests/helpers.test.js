import test from 'node:test';
import assert from 'node:assert/strict';
import { PagedResult, paginate } from '../wwwroot/js/api/pagination.js';
import { q } from '../wwwroot/js/api/queryBuilder.js';
import { eventBus } from '../wwwroot/js/api/eventBus.js';

test('page numbers collapse around the current page', () => {
    const paged = new PagedResult({ page: 10, pageSize: 10, totalCount: 200 });
    assert.deepEqual(paged.getPageNumbers(5), [1, '...', 8, 9, 10, 11, 12, '...', 20]);
    assert.equal(paged.from, 91);
    assert.equal(paged.to, 100);
});

test('paginate walks through every page', async () => {
    const all = [1, 2, 3, 4, 5];
    const fetchPage = async ({ page, pageSize }) => ({ items: all.slice((page - 1) * pageSize, page * pageSize), page, pageSize, totalCount: all.length });
    const seen = [];
    for await (const item of paginate(fetchPage, { pageSize: 2 })) seen.push(item);
    assert.deepEqual(seen, all);
});

test('query builder leaves out empty filters', () => {
    assert.deepEqual(q().search('  الرياض ').filter('status', '').filter('page', 0).sort('-createdAt').build(),
        { search: 'الرياض', page: 0, sort: '-createdAt' });
});

test('a failing listener does not stop the others', (t) => {
    t.mock.method(console, 'error', () => {});
    let received = null;
    const off = [eventBus.on('x', () => { throw new Error('boom'); }), eventBus.on('x', (v) => { received = v; })];
    eventBus.emit('x', 5);
    assert.equal(received, 5);
    off.forEach((f) => f());
});
