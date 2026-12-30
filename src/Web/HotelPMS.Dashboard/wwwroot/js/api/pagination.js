/**
 * Wrapper للـ response المُقسّم
 * يتعرّف تلقائياً على شكل response من ASP.NET Core
 */
export class PagedResult {
    constructor({ items = [], page = 1, pageSize = 20, totalCount = 0 }) {
        this.items = items;
        this.page = Number(page);
        this.pageSize = Number(pageSize);
        this.totalCount = Number(totalCount);
        this.totalPages = Math.max(1, Math.ceil(this.totalCount / this.pageSize));
        this.hasNext = this.page < this.totalPages;
        this.hasPrevious = this.page > 1;
        this.isEmpty = this.items.length === 0;
        this.from = this.totalCount === 0 ? 0 : (this.page - 1) * this.pageSize + 1;
        this.to = Math.min(this.page * this.pageSize, this.totalCount);
    }

    /** يتعرّف تلقائياً على شكل الـ response */
    static from(response) {
        if (!response) return new PagedResult({});

        // Shape 1: { items, page, pageSize, totalCount }
        if (response.items !== undefined) return new PagedResult(response);

        // Shape 2: { data, meta: { page, pageSize, totalCount } }
        if (response.data !== undefined && response.meta) {
            return new PagedResult({
                items: response.data,
                page: response.meta.page,
                pageSize: response.meta.pageSize,
                totalCount: response.meta.totalCount ?? response.meta.total,
            });
        }

        // Shape 3: مصفوفة عادية
        if (Array.isArray(response)) {
            return new PagedResult({ items: response, totalCount: response.length });
        }

        return new PagedResult({});
    }

    /** أرقام صفحات للعرض في UI - مثل: [1, 2, 3, '...', 10] */
    getPageNumbers(maxVisible = 7) {
        const pages = [];
        if (this.totalPages <= maxVisible) {
            for (let i = 1; i <= this.totalPages; i++) pages.push(i);
            return pages;
        }
        const half = Math.floor(maxVisible / 2);
        let start = Math.max(1, this.page - half);
        let end = Math.min(this.totalPages, start + maxVisible - 1);
        if (end - start < maxVisible - 1) start = Math.max(1, end - maxVisible + 1);

        if (start > 1) pages.push(1, start > 2 ? '...' : 2);
        for (let i = start; i <= end; i++) pages.push(i);
        if (end < this.totalPages) pages.push(end < this.totalPages - 1 ? '...' : end, this.totalPages);
        return pages;
    }
}

/**
 * Async iterator يجلب كل الصفحات تلقائياً
 * مثال:
 *   for await (const hotel of paginate((p) => apiClient.get('/properties', { params: p }).then((r) => r.data))) { ... }
 */
export async function* paginate(fetchFn, { pageSize = 50 } = {}) {
    let page = 1;
    while (true) {
        const result = PagedResult.from(await fetchFn({ page, pageSize }));
        for (const item of result.items) yield item;
        if (!result.hasNext) break;
        page++;
    }
}
