/**
 * Fluent query builder متوافق مع ASP.NET Core
 * مثال:
 *   new QueryBuilder().search('الرياض').sort('-createdAt').page(1, 20).build()
 *   // -> { search: 'الرياض', sort: '-createdAt', page: 1, pageSize: 20 }
 */
export class QueryBuilder {
    #params = {};

    static create() {
        return new QueryBuilder();
    }

    page(page = 1, pageSize = 20) {
        this.#params.page = page;
        this.#params.pageSize = pageSize;
        return this;
    }

    search(term) {
        if (term?.trim()) this.#params.search = term.trim();
        return this;
    }

    /** "-createdAt" تعني تنازلي، "createdAt" تصاعدي */
    sort(field) {
        if (field) this.#params.sort = field;
        return this;
    }

    filter(field, value) {
        if (value !== undefined && value !== null && value !== '') {
            this.#params[field] = value;
        }
        return this;
    }

    /** فلاتر دفعة واحدة من object */
    filters(obj = {}) {
        Object.entries(obj).forEach(([k, v]) => this.filter(k, v));
        return this;
    }

    /** إضافة علاقات (Include في EF Core) */
    include(...relations) {
        if (relations.length) this.#params.include = relations.join(',');
        return this;
    }

    /** أي parameter مخصص */
    raw(key, value) {
        this.#params[key] = value;
        return this;
    }

    build() {
        return { ...this.#params };
    }

    toString() {
        return new URLSearchParams(this.#params).toString();
    }
}

// Helper مختصر للاستخدام السريع
export const q = () => new QueryBuilder();
